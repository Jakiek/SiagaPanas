-- =============================================================================
-- SiagaPanas: skema database (PostgreSQL 17)
-- Sumber: docs/rancangan/SiagaPanas_Junpro.md §5 dan docs/kontrak-domain.md.
--
-- !!! PERINGATAN: SKRIP INI MENGHAPUS SELURUH ISI SCHEMA public !!!
-- !!! (DROP SCHEMA public CASCADE) lalu membuatnya ulang dari nol.       !!!
-- Jalankan HANYA pada database khusus SiagaPanas (mis. `siagapanas`).
--
-- Urutan: setup.sql -> functions.sql -> seed.sql -> tests/uji_db.sql
--
-- Konvensi:
--   * Waktu    : timestamp tanpa zona, berisi waktu lokal WIB (Asia/Jakarta),
--                sesuai keluaran Open-Meteo dengan timezone=Asia/Jakarta.
--   * Ukuran   : double precision (cocok dengan `double` di C#).
--   * Level    : smallint 0..4 (0 Aman, 1 Waspada, 2 Sangat Waspada,
--                3 Bahaya, 4 Bahaya Ekstrem).
--   * Enum     : kolom text + CHECK dengan string DB dari kontrak domain.
-- =============================================================================
\set ON_ERROR_STOP on
SET client_encoding = 'UTF8';

SET client_min_messages = warning;   -- sembunyikan NOTICE "drop cascades"
DROP SCHEMA IF EXISTS public CASCADE;
CREATE SCHEMA public;
GRANT ALL ON SCHEMA public TO public;

-- -----------------------------------------------------------------------------
-- Fungsi bantu waktu WIB (dipakai DEFAULT kolom, trigger, dan seed)
-- clock_timestamp() agar berubah di dalam satu transaksi (penting bagi trigger).
-- -----------------------------------------------------------------------------
CREATE FUNCTION fn_sekarang_wib() RETURNS timestamp
LANGUAGE sql VOLATILE AS
$$ SELECT clock_timestamp() AT TIME ZONE 'Asia/Jakarta' $$;

CREATE FUNCTION fn_hari_ini_wib() RETURNS date
LANGUAGE sql VOLATILE AS
$$ SELECT (clock_timestamp() AT TIME ZONE 'Asia/Jakarta')::date $$;

COMMENT ON FUNCTION fn_sekarang_wib() IS 'Waktu sekarang di WIB sebagai timestamp tanpa zona.';
COMMENT ON FUNCTION fn_hari_ini_wib() IS 'Tanggal hari ini di WIB (bukan zona sesi server).';

-- -----------------------------------------------------------------------------
-- Tabel referensi
-- -----------------------------------------------------------------------------
CREATE TABLE ambang_risiko (
    level      smallint PRIMARY KEY CHECK (level BETWEEN 0 AND 4),
    nama       text NOT NULL CHECK (char_length(btrim(nama)) > 0),
    hi_min_c   double precision,            -- NULL = tanpa batas bawah (level 0)
    hi_max_c   double precision,            -- NULL = tanpa batas atas (level 4)
    warna_hex  text NOT NULL CHECK (warna_hex ~ '^#[0-9A-Fa-f]{6}$'),
    CHECK (hi_min_c IS NULL OR hi_max_c IS NULL OR hi_min_c < hi_max_c)
);
COMMENT ON TABLE ambang_risiko IS
  'Referensi 5 level risiko heat index (kategori NOAA, derajat Celsius). Batas bawah inklusif, batas atas eksklusif (= batas bawah level berikutnya). Warna untuk UI.';

CREATE TABLE ambang_wbgt (
    id              integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    profil_peserta  text NOT NULL CHECK (profil_peserta IN ('terlatih','belum_terlatih')),
    level           smallint NOT NULL REFERENCES ambang_risiko(level),
    wbgt_min_c      double precision NOT NULL,   -- inklusif, resolusi 0,1 C (baris pertama = 0)
    wbgt_max_c      double precision,            -- inklusif; NULL = tanpa batas atas
    aksi_singkat    text NOT NULL CHECK (char_length(btrim(aksi_singkat)) BETWEEN 1 AND 60),
    UNIQUE (profil_peserta, level),
    CHECK (wbgt_max_c IS NULL OR wbgt_max_c >= wbgt_min_c)
);
COMMENT ON TABLE ambang_wbgt IS
  'Ambang aksi WBGT (sWBGT) per profil peserta untuk kegiatan olahraga, dipetakan ke level 0..4. Batas min/max inklusif, resolusi 0,1 C; cari dengan WBGT dibulatkan 1 desimal. Sumber: ACSM 2023 Tabel 7 Kategori 3 (docs/riset/wbgt-acsm-2023.md).';

CREATE TABLE kota_referensi (
    id        integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    nama      text NOT NULL UNIQUE CHECK (char_length(btrim(nama)) > 0),
    provinsi  text NOT NULL CHECK (char_length(btrim(provinsi)) > 0),
    lat       double precision NOT NULL CHECK (lat BETWEEN -90 AND 90),
    lon       double precision NOT NULL CHECK (lon BETWEEN -180 AND 180)
);
COMMENT ON TABLE kota_referensi IS
  'Daftar 12 kota Indonesia untuk halaman Jelajah Kota (peringkat risiko panas 7 hari). Sumber: docs/riset/kota-referensi.md.';

CREATE TABLE aksi_rekomendasi (
    id            integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    jenis_lokasi  text NOT NULL CHECK (jenis_lokasi IN ('sekolah','puskesmas','tempat_kerja','olahraga')),
    level         smallint NOT NULL REFERENCES ambang_risiko(level),
    urutan        integer NOT NULL CHECK (urutan >= 1),
    teks          text NOT NULL CHECK (char_length(btrim(teks)) > 0),
    sumber        text,
    UNIQUE (jenis_lokasi, level, urutan)
);
COMMENT ON TABLE aksi_rekomendasi IS
  'Aksi yang direkomendasikan per jenis lokasi dan level risiko; dasar checklist harian. Kolom sumber mencatat rujukan. Sumber: docs/riset/aksi-rekomendasi.md.';

-- -----------------------------------------------------------------------------
-- Tabel utama
-- -----------------------------------------------------------------------------
CREATE TABLE pengguna (
    id             integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    -- Aturan sama dengan Pengguna.Username di Core: huruf kecil a-z, angka, '_' dan '.', 3-30 karakter.
    username       text NOT NULL UNIQUE CHECK (username ~ '^[a-z0-9_.]{3,30}$'),
    password_hash  text NOT NULL CHECK (char_length(password_hash) > 0),
    nama           text NOT NULL CHECK (char_length(btrim(nama)) BETWEEN 1 AND 80),
    peran          text NOT NULL CHECK (peran IN ('admin','petugas')),
    aktif          boolean NOT NULL DEFAULT true,
    dibuat_pada    timestamp NOT NULL DEFAULT fn_sekarang_wib()
);
COMMENT ON TABLE pengguna IS
  'Akun aplikasi (Admin/Petugas). password_hash berformat pbkdf2-sha256$100000$<salt>$<hash>; hak akses diatur di aplikasi lewat peran.';

CREATE TABLE lokasi (
    id               integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    nama             text NOT NULL CHECK (char_length(btrim(nama)) BETWEEN 1 AND 80),
    jenis            text NOT NULL CHECK (jenis IN ('sekolah','puskesmas','tempat_kerja','olahraga')),
    alamat           text,
    lat              double precision NOT NULL CHECK (lat BETWEEN -90 AND 90),
    lon              double precision NOT NULL CHECK (lon BETWEEN -180 AND 180),
    dibuat_oleh      integer REFERENCES pengguna(id) ON DELETE SET NULL,
    dibuat_pada      timestamp NOT NULL DEFAULT fn_sekarang_wib(),
    diperbarui_pada  timestamp NOT NULL DEFAULT fn_sekarang_wib()
);
COMMENT ON TABLE lokasi IS
  'Lokasi yang dipantau: sekolah, puskesmas, tempat kerja, atau lapangan/rute olahraga, lengkap dengan koordinat. Induk dari data cuaca, kegiatan, penilaian, checklist, dan insiden (CASCADE).';

CREATE TABLE kelompok_rentan (
    id         integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    lokasi_id  integer NOT NULL REFERENCES lokasi(id) ON DELETE CASCADE,
    kategori   text NOT NULL CHECK (kategori IN ('anak','lansia','ibu_hamil','penyakit_kronis','pekerja_lapangan')),
    jumlah     integer NOT NULL CHECK (jumlah >= 0),
    UNIQUE (lokasi_id, kategori)
);
COMMENT ON TABLE kelompok_rentan IS
  'Jumlah orang rentan panas per kategori di sebuah lokasi; jumlah > 0 menaikkan level efektif satu tingkat.';

CREATE TABLE kegiatan (
    id               integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    lokasi_id        integer NOT NULL REFERENCES lokasi(id) ON DELETE CASCADE,
    nama             text NOT NULL CHECK (char_length(btrim(nama)) BETWEEN 1 AND 100),
    mulai            timestamp NOT NULL,
    selesai          timestamp NOT NULL,
    intensitas       text NOT NULL DEFAULT 'sedang' CHECK (intensitas IN ('ringan','sedang','berat')),
    luar_ruang       boolean NOT NULL DEFAULT true,
    jenis_olahraga   text CHECK (jenis_olahraga IN ('lari','sepak_bola','bersepeda','hiking','lainnya')),
    profil_peserta   text CHECK (profil_peserta IN ('terlatih','belum_terlatih')),
    jumlah_peserta   integer NOT NULL DEFAULT 0 CHECK (jumlah_peserta >= 0),
    status           text NOT NULL DEFAULT 'terjadwal' CHECK (status IN ('terjadwal','dipindah','dibatalkan','selesai')),
    dibuat_pada      timestamp NOT NULL DEFAULT fn_sekarang_wib(),
    diperbarui_pada  timestamp NOT NULL DEFAULT fn_sekarang_wib(),
    CONSTRAINT ck_kegiatan_waktu CHECK (selesai > mulai),
    -- sama dengan Kegiatan.DurasiMaksimalJam di Core
    CONSTRAINT ck_kegiatan_durasi CHECK (selesai - mulai <= interval '12 hours'),
    -- jenis_olahraga dan profil_peserta harus sama-sama terisi (kegiatan olahraga) atau sama-sama kosong (kegiatan umum)
    CONSTRAINT ck_kegiatan_olahraga_lengkap CHECK ((jenis_olahraga IS NULL) = (profil_peserta IS NULL))
);
COMMENT ON TABLE kegiatan IS
  'Jadwal kegiatan di sebuah lokasi. Jika jenis_olahraga terisi (wajib bersama profil_peserta), kegiatan dinilai dengan WBGT; jika kosong, dengan heat index.';

CREATE TABLE pembacaan_cuaca (
    id            integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    lokasi_id     integer NOT NULL REFERENCES lokasi(id) ON DELETE CASCADE,
    waktu         timestamp NOT NULL,
    suhu_c        double precision NOT NULL CHECK (suhu_c BETWEEN -50 AND 70),   -- sama dengan PembacaanCuaca.SuhuMinC/SuhuMaksC
    kelembapan    double precision NOT NULL CHECK (kelembapan BETWEEN 0 AND 100),
    -- bukan NaN/Infinity (model PembacaanCuaca menolaknya); NaN > -Infinity benar tetapi NaN < Infinity salah
    suhu_semu_c   double precision CHECK (suhu_semu_c IS NULL OR (suhu_semu_c > '-Infinity' AND suhu_semu_c < 'Infinity')),
    indeks_uv     double precision CHECK (indeks_uv IS NULL OR (indeks_uv >= 0 AND indeks_uv < 'Infinity')),
    -- radiasi langsung normal (DNI, W/m²); NULL = tidak diketahui (WBGT dihitung dengan rumus siang, konservatif)
    radiasi_langsung double precision CHECK (radiasi_langsung IS NULL OR (radiasi_langsung >= 0 AND radiasi_langsung < 'Infinity')),
    diambil_pada  timestamp NOT NULL DEFAULT fn_sekarang_wib(),
    UNIQUE (lokasi_id, waktu)
);
COMMENT ON TABLE pembacaan_cuaca IS
  'Data cuaca per jam per lokasi (suhu, kelembapan, suhu semu, UV, radiasi langsung) dari Open-Meteo. Sekaligus cache untuk mode offline; satu baris per (lokasi, jam).';

CREATE TABLE penilaian_risiko (
    id             integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    lokasi_id      integer NOT NULL REFERENCES lokasi(id) ON DELETE CASCADE,
    kegiatan_id    integer REFERENCES kegiatan(id) ON DELETE CASCADE,
    waktu          timestamp NOT NULL,
    metode         text NOT NULL CHECK (metode IN ('heat_index','wbgt')),
    nilai_c        double precision NOT NULL,
    level_dasar    smallint NOT NULL CHECK (level_dasar BETWEEN 0 AND 4),
    level_efektif  smallint NOT NULL CHECK (level_efektif BETWEEN 0 AND 4),
    dibuat_pada    timestamp NOT NULL DEFAULT fn_sekarang_wib(),
    CHECK (level_efektif >= level_dasar)
);
COMMENT ON TABLE penilaian_risiko IS
  'Hasil penilaian risiko per jam: nilai heat index/WBGT, level dasar, dan level efektif. kegiatan_id kosong = penilaian umum lokasi (dashboard). Satu baris per (lokasi, kegiatan atau 0, waktu, metode): ux_penilaian_risiko. Menghapus kegiatan menghapus penilaiannya (CASCADE).';

CREATE TABLE checklist_aksi (
    id              integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    lokasi_id       integer NOT NULL REFERENCES lokasi(id) ON DELETE CASCADE,
    tanggal         date NOT NULL,
    aksi_id         integer NOT NULL REFERENCES aksi_rekomendasi(id) ON DELETE CASCADE,
    selesai         boolean NOT NULL DEFAULT false,
    dicentang_oleh  integer REFERENCES pengguna(id) ON DELETE SET NULL,
    waktu_centang   timestamp,
    UNIQUE (lokasi_id, tanggal, aksi_id)
);
COMMENT ON TABLE checklist_aksi IS
  'Status centang aksi harian per lokasi: siapa dan kapan mencentang tiap aksi_rekomendasi pada suatu tanggal.';

CREATE TABLE insiden (
    id            integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    lokasi_id     integer NOT NULL REFERENCES lokasi(id) ON DELETE CASCADE,
    waktu         timestamp NOT NULL,
    kategori      text NOT NULL CHECK (kategori IN ('pingsan','dehidrasi','kram_panas','kelelahan_panas','heat_stroke','lainnya')),
    jumlah_orang  integer NOT NULL CHECK (jumlah_orang >= 1),
    tindakan      text CHECK (tindakan IS NULL OR char_length(tindakan) <= 500),   -- sama dengan Insiden.TindakanMaksimal
    dicatat_oleh  integer REFERENCES pengguna(id) ON DELETE SET NULL
);
COMMENT ON TABLE insiden IS
  'Catatan insiden terkait panas (pingsan, dehidrasi, kram, dll.) per lokasi, termasuk jumlah orang terdampak dan tindakan.';

-- -----------------------------------------------------------------------------
-- Index
-- -----------------------------------------------------------------------------
CREATE INDEX ix_pembacaan_cuaca_lokasi_waktu  ON pembacaan_cuaca  (lokasi_id, waktu DESC);
CREATE INDEX ix_penilaian_risiko_lokasi_waktu ON penilaian_risiko (lokasi_id, waktu DESC);
CREATE INDEX ix_insiden_lokasi_waktu          ON insiden          (lokasi_id, waktu DESC);
CREATE INDEX ix_kegiatan_lokasi_mulai         ON kegiatan         (lokasi_id, mulai);
CREATE INDEX ix_penilaian_risiko_kegiatan     ON penilaian_risiko (kegiatan_id) WHERE kegiatan_id IS NOT NULL;
-- Keunikan penilaian (kegiatan_id NULL = penilaian umum, dipetakan ke 0 karena id identity selalu >= 1).
-- Dasar ON CONFLICT di st_simpan_penilaian, sehingga penyimpanan bersamaan tidak menggandakan baris.
CREATE UNIQUE INDEX ux_penilaian_risiko ON penilaian_risiko (lokasi_id, COALESCE(kegiatan_id, 0), waktu, metode);
CREATE INDEX ix_checklist_aksi_aksi           ON checklist_aksi   (aksi_id);

-- -----------------------------------------------------------------------------
-- Trigger diperbarui_pada
-- -----------------------------------------------------------------------------
CREATE FUNCTION trg_set_diperbarui_pada() RETURNS trigger
LANGUAGE plpgsql AS
$$
BEGIN
    NEW.diperbarui_pada := fn_sekarang_wib();
    RETURN NEW;
END;
$$;
COMMENT ON FUNCTION trg_set_diperbarui_pada() IS 'Mengisi diperbarui_pada dengan waktu WIB saat baris diubah.';

CREATE TRIGGER trg_lokasi_diperbarui
    BEFORE UPDATE ON lokasi
    FOR EACH ROW EXECUTE FUNCTION trg_set_diperbarui_pada();

CREATE TRIGGER trg_kegiatan_diperbarui
    BEFORE UPDATE ON kegiatan
    FOR EACH ROW EXECUTE FUNCTION trg_set_diperbarui_pada();
