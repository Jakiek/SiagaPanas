-- =============================================================================
-- SiagaPanas: fungsi SQL (lapisan Data C# HANYA memanggil fungsi ini, terparameter)
-- Jalankan setelah setup.sql. Aman dijalankan ulang (menjatuhkan lalu membuat ulang
-- semua fungsi st_* dan fn_ringkasan_bulanan / fn_jam_berbahaya).
--
-- KONVENSI
--   * Parameter berawalan p_. Semua waktu = timestamp WIB tanpa zona.
--   * Rentang waktu: [dari, sampai) (dari inklusif, sampai eksklusif); NULL = tanpa batas.
--   * Fungsi st_insert_*  : mengembalikan id baru (integer).
--   * Fungsi st_update_*, st_delete_*, st_ubah_*: mengembalikan jumlah baris terdampak
--     (0 = id tidak ditemukan, 1 = berhasil).
--   * Pelanggaran constraint dilempar apa adanya (SQLSTATE 23505 unik, 23514 CHECK,
--     23503 FK, 23502 NOT NULL); kesalahan argumen lain memakai SQLSTATE 22023.
--   * Tanpa SELECT *: kolom keluaran selalu eksplisit (lihat RETURNS TABLE).
--
-- RINGKASAN BULANAN: dipilih SATU fungsi yang mengembalikan SATU baris
--   fn_ringkasan_bulanan(p_lokasi_id, p_tahun, p_bulan)
--   -> hari_aman, hari_waspada, hari_sangat_waspada, hari_bahaya, hari_ekstrem,
--      hari_tanpa_data, jumlah_insiden, orang_terdampak, kegiatan_dipindah,
--      kegiatan_dibatalkan
--   "Hari per level" = jumlah hari pada bulan itu yang level_efektif TERTINGGI-nya
--   (dari penilaian_risiko metode heat_index, kegiatan_id NULL) sama dengan level itu.
--   p_lokasi_id NULL = gabungan semua lokasi (satuan "lokasi-hari").
--   hari_tanpa_data = hari (x lokasi) dalam bulan itu yang belum punya penilaian.
--   Insiden dihitung dari insiden.waktu, kegiatan dari kegiatan.mulai pada bulan itu.
-- =============================================================================
\set ON_ERROR_STOP on
SET client_encoding = 'UTF8';

-- Hapus versi lama supaya perubahan tipe kembalian tidak menggagalkan CREATE.
DO $$
DECLARE r record;
BEGIN
    FOR r IN
        SELECT p.oid::regprocedure AS sig
        FROM pg_proc p
        JOIN pg_namespace n ON n.oid = p.pronamespace
        WHERE n.nspname = 'public'
          AND (p.proname LIKE 'st\_%' OR p.proname IN ('fn_ringkasan_bulanan', 'fn_jam_berbahaya'))
          -- jangan menyentuh fungsi milik ekstensi (mis. nama berawalan st_ dari PostGIS)
          AND NOT EXISTS (SELECT 1 FROM pg_depend d WHERE d.objid = p.oid AND d.deptype = 'e')
    LOOP
        EXECUTE 'DROP FUNCTION ' || r.sig;
    END LOOP;
END
$$;

-- =============================================================================
-- PENGGUNA
-- =============================================================================
CREATE FUNCTION st_insert_pengguna(
    p_username text, p_password_hash text, p_nama text, p_peran text, p_aktif boolean DEFAULT true
) RETURNS integer LANGUAGE sql AS
$$
    INSERT INTO pengguna (username, password_hash, nama, peran, aktif)
    VALUES (p_username, p_password_hash, p_nama, p_peran, p_aktif)
    RETURNING id;
$$;

-- Tidak mengubah password (pakai st_update_password).
CREATE FUNCTION st_update_pengguna(
    p_id integer, p_username text, p_nama text, p_peran text, p_aktif boolean
) RETURNS integer LANGUAGE sql AS
$$
    WITH u AS (
        UPDATE pengguna SET username = p_username, nama = p_nama, peran = p_peran, aktif = p_aktif
        WHERE id = p_id RETURNING 1
    ) SELECT count(*)::integer FROM u;
$$;

CREATE FUNCTION st_update_password(p_id integer, p_password_hash text)
RETURNS integer LANGUAGE sql AS
$$
    WITH u AS (
        UPDATE pengguna SET password_hash = p_password_hash WHERE id = p_id RETURNING 1
    ) SELECT count(*)::integer FROM u;
$$;

CREATE FUNCTION st_delete_pengguna(p_id integer)
RETURNS integer LANGUAGE sql AS
$$
    WITH d AS (DELETE FROM pengguna WHERE id = p_id RETURNING 1)
    SELECT count(*)::integer FROM d;
$$;

-- Tanpa password_hash. p_id NULL = semua pengguna.
CREATE FUNCTION st_select_pengguna(p_id integer DEFAULT NULL)
RETURNS TABLE (id integer, username text, nama text, peran text, aktif boolean, dibuat_pada timestamp)
LANGUAGE sql STABLE AS
$$
    SELECT u.id, u.username, u.nama, u.peran, u.aktif, u.dibuat_pada
    FROM pengguna u
    WHERE p_id IS NULL OR u.id = p_id
    ORDER BY u.id;
$$;

-- Untuk login: menyertakan password_hash dan aktif. Pencocokan persis (peka huruf besar/kecil).
CREATE FUNCTION st_select_pengguna_by_username(p_username text)
RETURNS TABLE (id integer, username text, password_hash text, nama text, peran text, aktif boolean, dibuat_pada timestamp)
LANGUAGE sql STABLE AS
$$
    SELECT u.id, u.username, u.password_hash, u.nama, u.peran, u.aktif, u.dibuat_pada
    FROM pengguna u
    WHERE u.username = p_username;
$$;

-- Semua pengguna sekaligus dengan password_hash (satu kueri; pengganti N+1 st_select_pengguna_by_username).
-- Hanya untuk lapisan Data yang memuat objek Pengguna; hash tidak boleh sampai ke layar atau log.
CREATE FUNCTION st_select_pengguna_lengkap()
RETURNS TABLE (id integer, username text, password_hash text, nama text, peran text, aktif boolean, dibuat_pada timestamp)
LANGUAGE sql STABLE AS
$$
    SELECT u.id, u.username, u.password_hash, u.nama, u.peran, u.aktif, u.dibuat_pada
    FROM pengguna u
    ORDER BY u.id;
$$;

-- =============================================================================
-- LOKASI dan KELOMPOK RENTAN
-- =============================================================================
CREATE FUNCTION st_insert_lokasi(
    p_nama text, p_jenis text, p_alamat text, p_lat double precision, p_lon double precision,
    p_dibuat_oleh integer DEFAULT NULL
) RETURNS integer LANGUAGE sql AS
$$
    INSERT INTO lokasi (nama, jenis, alamat, lat, lon, dibuat_oleh)
    VALUES (p_nama, p_jenis, p_alamat, p_lat, p_lon, p_dibuat_oleh)
    RETURNING id;
$$;

CREATE FUNCTION st_update_lokasi(
    p_id integer, p_nama text, p_jenis text, p_alamat text, p_lat double precision, p_lon double precision
) RETURNS integer LANGUAGE sql AS
$$
    WITH u AS (
        UPDATE lokasi SET nama = p_nama, jenis = p_jenis, alamat = p_alamat, lat = p_lat, lon = p_lon
        WHERE id = p_id RETURNING 1
    ) SELECT count(*)::integer FROM u;
$$;

-- Menghapus lokasi beserta anak-anaknya (CASCADE).
CREATE FUNCTION st_delete_lokasi(p_id integer)
RETURNS integer LANGUAGE sql AS
$$
    WITH d AS (DELETE FROM lokasi WHERE id = p_id RETURNING 1)
    SELECT count(*)::integer FROM d;
$$;

CREATE FUNCTION st_select_lokasi(p_id integer DEFAULT NULL)
RETURNS TABLE (id integer, nama text, jenis text, alamat text, lat double precision, lon double precision,
               dibuat_oleh integer, dibuat_pada timestamp, diperbarui_pada timestamp)
LANGUAGE sql STABLE AS
$$
    SELECT l.id, l.nama, l.jenis, l.alamat, l.lat, l.lon, l.dibuat_oleh, l.dibuat_pada, l.diperbarui_pada
    FROM lokasi l
    WHERE p_id IS NULL OR l.id = p_id
    ORDER BY l.nama, l.id;
$$;

-- Mengganti SELURUH kelompok rentan sebuah lokasi secara atomik. Mengembalikan jumlah baris tersimpan.
-- Array kosong/NULL = hapus semua. Panjang p_kategori dan p_jumlah harus sama.
CREATE FUNCTION st_simpan_kelompok_rentan(p_lokasi_id integer, p_kategori text[], p_jumlah integer[])
RETURNS integer LANGUAGE plpgsql AS
$$
DECLARE
    v_n integer;
BEGIN
    IF COALESCE(cardinality(p_kategori), 0) <> COALESCE(cardinality(p_jumlah), 0) THEN
        RAISE EXCEPTION 'Panjang p_kategori (%) dan p_jumlah (%) harus sama',
            COALESCE(cardinality(p_kategori), 0), COALESCE(cardinality(p_jumlah), 0)
            USING ERRCODE = '22023';
    END IF;
    IF NOT EXISTS (SELECT 1 FROM lokasi WHERE id = p_lokasi_id) THEN
        RAISE EXCEPTION 'Lokasi % tidak ditemukan', p_lokasi_id USING ERRCODE = '23503';
    END IF;

    DELETE FROM kelompok_rentan WHERE lokasi_id = p_lokasi_id;
    INSERT INTO kelompok_rentan (lokasi_id, kategori, jumlah)
    SELECT p_lokasi_id, t.kategori, t.jumlah
    FROM unnest(p_kategori, p_jumlah) AS t(kategori, jumlah);
    GET DIAGNOSTICS v_n = ROW_COUNT;
    RETURN v_n;
END
$$;

-- p_lokasi_id NULL = semua lokasi.
CREATE FUNCTION st_select_kelompok_rentan(p_lokasi_id integer DEFAULT NULL)
RETURNS TABLE (id integer, lokasi_id integer, kategori text, jumlah integer)
LANGUAGE sql STABLE AS
$$
    SELECT k.id, k.lokasi_id, k.kategori, k.jumlah
    FROM kelompok_rentan k
    WHERE p_lokasi_id IS NULL OR k.lokasi_id = p_lokasi_id
    ORDER BY k.lokasi_id, k.kategori;
$$;

-- =============================================================================
-- KEGIATAN
-- =============================================================================
CREATE FUNCTION st_insert_kegiatan(
    p_lokasi_id integer, p_nama text, p_mulai timestamp, p_selesai timestamp,
    p_intensitas text, p_luar_ruang boolean,
    p_jenis_olahraga text DEFAULT NULL, p_profil_peserta text DEFAULT NULL,
    p_jumlah_peserta integer DEFAULT 0, p_status text DEFAULT 'terjadwal'
) RETURNS integer LANGUAGE sql AS
$$
    INSERT INTO kegiatan (lokasi_id, nama, mulai, selesai, intensitas, luar_ruang,
                          jenis_olahraga, profil_peserta, jumlah_peserta, status)
    VALUES (p_lokasi_id, p_nama, p_mulai, p_selesai, p_intensitas, p_luar_ruang,
            p_jenis_olahraga, p_profil_peserta, p_jumlah_peserta, p_status)
    RETURNING id;
$$;

CREATE FUNCTION st_update_kegiatan(
    p_id integer, p_lokasi_id integer, p_nama text, p_mulai timestamp, p_selesai timestamp,
    p_intensitas text, p_luar_ruang boolean, p_jenis_olahraga text, p_profil_peserta text,
    p_jumlah_peserta integer, p_status text
) RETURNS integer LANGUAGE sql AS
$$
    WITH u AS (
        UPDATE kegiatan SET lokasi_id = p_lokasi_id, nama = p_nama, mulai = p_mulai, selesai = p_selesai,
               intensitas = p_intensitas, luar_ruang = p_luar_ruang, jenis_olahraga = p_jenis_olahraga,
               profil_peserta = p_profil_peserta, jumlah_peserta = p_jumlah_peserta, status = p_status
        WHERE id = p_id RETURNING 1
    ) SELECT count(*)::integer FROM u;
$$;

CREATE FUNCTION st_ubah_status_kegiatan(p_id integer, p_status text)
RETURNS integer LANGUAGE sql AS
$$
    WITH u AS (UPDATE kegiatan SET status = p_status WHERE id = p_id RETURNING 1)
    SELECT count(*)::integer FROM u;
$$;

CREATE FUNCTION st_delete_kegiatan(p_id integer)
RETURNS integer LANGUAGE sql AS
$$
    WITH d AS (DELETE FROM kegiatan WHERE id = p_id RETURNING 1)
    SELECT count(*)::integer FROM d;
$$;

-- Filter semuanya opsional. Rentang waktu memilih kegiatan yang BERIRISAN dengan [p_dari, p_sampai):
-- mulai < p_sampai DAN selesai > p_dari. Urut mulai naik.
CREATE FUNCTION st_select_kegiatan(
    p_lokasi_id integer DEFAULT NULL, p_dari timestamp DEFAULT NULL, p_sampai timestamp DEFAULT NULL,
    p_id integer DEFAULT NULL
) RETURNS TABLE (id integer, lokasi_id integer, lokasi_nama text, nama text, mulai timestamp, selesai timestamp,
                 intensitas text, luar_ruang boolean, jenis_olahraga text, profil_peserta text,
                 jumlah_peserta integer, status text, dibuat_pada timestamp, diperbarui_pada timestamp)
LANGUAGE sql STABLE AS
$$
    SELECT g.id, g.lokasi_id, l.nama, g.nama, g.mulai, g.selesai, g.intensitas, g.luar_ruang,
           g.jenis_olahraga, g.profil_peserta, g.jumlah_peserta, g.status, g.dibuat_pada, g.diperbarui_pada
    FROM kegiatan g
    JOIN lokasi l ON l.id = g.lokasi_id
    WHERE (p_id IS NULL OR g.id = p_id)
      AND (p_lokasi_id IS NULL OR g.lokasi_id = p_lokasi_id)
      AND (p_sampai IS NULL OR g.mulai < p_sampai)
      AND (p_dari IS NULL OR g.selesai > p_dari)
    ORDER BY g.mulai, g.id;
$$;

-- =============================================================================
-- INSIDEN
-- =============================================================================
CREATE FUNCTION st_insert_insiden(
    p_lokasi_id integer, p_waktu timestamp, p_kategori text, p_jumlah_orang integer,
    p_tindakan text DEFAULT NULL, p_dicatat_oleh integer DEFAULT NULL
) RETURNS integer LANGUAGE sql AS
$$
    INSERT INTO insiden (lokasi_id, waktu, kategori, jumlah_orang, tindakan, dicatat_oleh)
    VALUES (p_lokasi_id, p_waktu, p_kategori, p_jumlah_orang, p_tindakan, p_dicatat_oleh)
    RETURNING id;
$$;

-- Tidak memindahkan lokasi dan tidak mengubah pencatat awal.
CREATE FUNCTION st_update_insiden(
    p_id integer, p_waktu timestamp, p_kategori text, p_jumlah_orang integer, p_tindakan text
) RETURNS integer LANGUAGE sql AS
$$
    WITH u AS (
        UPDATE insiden SET waktu = p_waktu, kategori = p_kategori, jumlah_orang = p_jumlah_orang,
               tindakan = p_tindakan
        WHERE id = p_id RETURNING 1
    ) SELECT count(*)::integer FROM u;
$$;

CREATE FUNCTION st_delete_insiden(p_id integer)
RETURNS integer LANGUAGE sql AS
$$
    WITH d AS (DELETE FROM insiden WHERE id = p_id RETURNING 1)
    SELECT count(*)::integer FROM d;
$$;

-- Filter opsional; waktu dalam [p_dari, p_sampai). Urut waktu terbaru dulu.
CREATE FUNCTION st_select_insiden(
    p_lokasi_id integer DEFAULT NULL, p_dari timestamp DEFAULT NULL, p_sampai timestamp DEFAULT NULL,
    p_id integer DEFAULT NULL
) RETURNS TABLE (id integer, lokasi_id integer, lokasi_nama text, waktu timestamp, kategori text,
                 jumlah_orang integer, tindakan text, dicatat_oleh integer, dicatat_oleh_nama text)
LANGUAGE sql STABLE AS
$$
    SELECT i.id, i.lokasi_id, l.nama, i.waktu, i.kategori, i.jumlah_orang, i.tindakan, i.dicatat_oleh, u.nama
    FROM insiden i
    JOIN lokasi l ON l.id = i.lokasi_id
    LEFT JOIN pengguna u ON u.id = i.dicatat_oleh
    WHERE (p_id IS NULL OR i.id = p_id)
      AND (p_lokasi_id IS NULL OR i.lokasi_id = p_lokasi_id)
      AND (p_dari IS NULL OR i.waktu >= p_dari)
      AND (p_sampai IS NULL OR i.waktu < p_sampai)
    ORDER BY i.waktu DESC, i.id DESC;
$$;

-- =============================================================================
-- PEMBACAAN CUACA (cache offline)
-- =============================================================================
-- Upsert massal. Semua array sejajar dengan p_waktu; p_suhu_semu dan p_uv boleh NULL
-- (dianggap semua NULL). Waktu ganda dalam satu panggilan: yang terakhir menang.
-- ON CONFLICT (lokasi_id, waktu) DO UPDATE, termasuk diambil_pada. Mengembalikan jumlah baris
-- yang disisipkan atau diperbarui.
CREATE FUNCTION st_upsert_pembacaan_cuaca(
    p_lokasi_id integer, p_waktu timestamp[], p_suhu double precision[], p_kelembapan double precision[],
    p_suhu_semu double precision[] DEFAULT NULL, p_uv double precision[] DEFAULT NULL,
    p_radiasi double precision[] DEFAULT NULL
) RETURNS integer LANGUAGE plpgsql AS
$$
DECLARE
    v_n integer;
    v_len integer := COALESCE(cardinality(p_waktu), 0);
BEGIN
    IF COALESCE(cardinality(p_suhu), 0) <> v_len
       OR COALESCE(cardinality(p_kelembapan), 0) <> v_len
       OR (p_suhu_semu IS NOT NULL AND cardinality(p_suhu_semu) <> v_len)
       OR (p_uv IS NOT NULL AND cardinality(p_uv) <> v_len)
       OR (p_radiasi IS NOT NULL AND cardinality(p_radiasi) <> v_len) THEN
        RAISE EXCEPTION 'Panjang array pembacaan cuaca tidak sama dengan p_waktu (%)', v_len
            USING ERRCODE = '22023';
    END IF;
    IF v_len = 0 THEN
        RETURN 0;
    END IF;

    INSERT INTO pembacaan_cuaca (lokasi_id, waktu, suhu_c, kelembapan, suhu_semu_c, indeks_uv, radiasi_langsung)
    SELECT p_lokasi_id, d.waktu, d.suhu, d.rh, d.semu, d.uv, d.radiasi
    FROM (
        SELECT DISTINCT ON (t.waktu) t.waktu, t.suhu, t.rh, t.semu, t.uv, t.radiasi
        FROM unnest(p_waktu, p_suhu, p_kelembapan, p_suhu_semu, p_uv, p_radiasi)
             WITH ORDINALITY AS t(waktu, suhu, rh, semu, uv, radiasi, urut)
        ORDER BY t.waktu, t.urut DESC
    ) d
    ON CONFLICT (lokasi_id, waktu) DO UPDATE
       SET suhu_c       = EXCLUDED.suhu_c,
           kelembapan   = EXCLUDED.kelembapan,
           suhu_semu_c  = EXCLUDED.suhu_semu_c,
           indeks_uv    = EXCLUDED.indeks_uv,
           radiasi_langsung = EXCLUDED.radiasi_langsung,
           diambil_pada = fn_sekarang_wib();
    GET DIAGNOSTICS v_n = ROW_COUNT;
    RETURN v_n;
END
$$;

-- Waktu dalam [p_dari, p_sampai), urut naik.
CREATE FUNCTION st_select_pembacaan_cuaca(p_lokasi_id integer, p_dari timestamp DEFAULT NULL, p_sampai timestamp DEFAULT NULL)
RETURNS TABLE (lokasi_id integer, waktu timestamp, suhu_c double precision, kelembapan double precision,
               suhu_semu_c double precision, indeks_uv double precision, radiasi_langsung double precision,
               diambil_pada timestamp)
LANGUAGE sql STABLE AS
$$
    SELECT c.lokasi_id, c.waktu, c.suhu_c, c.kelembapan, c.suhu_semu_c, c.indeks_uv, c.radiasi_langsung, c.diambil_pada
    FROM pembacaan_cuaca c
    WHERE c.lokasi_id = p_lokasi_id
      AND (p_dari IS NULL OR c.waktu >= p_dari)
      AND (p_sampai IS NULL OR c.waktu < p_sampai)
    ORDER BY c.waktu;
$$;

-- =============================================================================
-- PENILAIAN RISIKO
-- =============================================================================
-- Simpan massal (idempoten dan aman bila dipanggil bersamaan): INSERT ... ON CONFLICT pada indeks unik
-- ux_penilaian_risiko (lokasi, kegiatan atau 0, waktu, metode), jadi penyegaran tiap 10 menit, atau dua
-- penyegaran yang berbarengan, tidak menggandakan data. Pasangan (waktu, metode) ganda dalam satu panggilan:
-- yang terakhir (indeks array terbesar) menang. Baris diurutkan (waktu, metode) agar dua panggilan bersamaan
-- mengunci baris dengan urutan sama (tanpa deadlock).
-- p_kegiatan_id NULL = penilaian umum lokasi. Semua array sejajar. Mengembalikan jumlah baris disisipkan atau diperbarui.
CREATE FUNCTION st_simpan_penilaian(
    p_lokasi_id integer, p_kegiatan_id integer, p_waktu timestamp[], p_metode text[],
    p_nilai_c double precision[], p_level_dasar smallint[], p_level_efektif smallint[]
) RETURNS integer LANGUAGE plpgsql AS
$$
DECLARE
    v_n integer;
    v_len integer := COALESCE(cardinality(p_waktu), 0);
BEGIN
    IF COALESCE(cardinality(p_metode), 0) <> v_len
       OR COALESCE(cardinality(p_nilai_c), 0) <> v_len
       OR COALESCE(cardinality(p_level_dasar), 0) <> v_len
       OR COALESCE(cardinality(p_level_efektif), 0) <> v_len THEN
        RAISE EXCEPTION 'Panjang array penilaian tidak sama dengan p_waktu (%)', v_len
            USING ERRCODE = '22023';
    END IF;
    IF v_len = 0 THEN
        RETURN 0;
    END IF;

    INSERT INTO penilaian_risiko (lokasi_id, kegiatan_id, waktu, metode, nilai_c, level_dasar, level_efektif)
    SELECT p_lokasi_id, p_kegiatan_id, d.waktu, d.metode, d.nilai, d.dasar, d.efektif
    FROM (
        SELECT DISTINCT ON (t.waktu, t.metode) t.waktu, t.metode, t.nilai, t.dasar, t.efektif
        FROM unnest(p_waktu, p_metode, p_nilai_c, p_level_dasar, p_level_efektif)
             WITH ORDINALITY AS t(waktu, metode, nilai, dasar, efektif, urut)
        ORDER BY t.waktu, t.metode, t.urut DESC
    ) d
    ON CONFLICT (lokasi_id, COALESCE(kegiatan_id, 0), waktu, metode) DO UPDATE
       SET nilai_c       = EXCLUDED.nilai_c,
           level_dasar   = EXCLUDED.level_dasar,
           level_efektif = EXCLUDED.level_efektif,
           dibuat_pada   = fn_sekarang_wib();
    GET DIAGNOSTICS v_n = ROW_COUNT;
    RETURN v_n;
END
$$;

-- p_kegiatan_id NULL -> hanya penilaian umum lokasi (kegiatan_id IS NULL); terisi -> penilaian kegiatan itu.
-- Waktu dalam [p_dari, p_sampai), urut naik.
CREATE FUNCTION st_select_penilaian(
    p_lokasi_id integer, p_dari timestamp DEFAULT NULL, p_sampai timestamp DEFAULT NULL,
    p_kegiatan_id integer DEFAULT NULL
) RETURNS TABLE (id integer, lokasi_id integer, kegiatan_id integer, waktu timestamp, metode text,
                 nilai_c double precision, level_dasar smallint, level_efektif smallint, dibuat_pada timestamp)
LANGUAGE sql STABLE AS
$$
    SELECT r.id, r.lokasi_id, r.kegiatan_id, r.waktu, r.metode, r.nilai_c, r.level_dasar, r.level_efektif, r.dibuat_pada
    FROM penilaian_risiko r
    WHERE r.lokasi_id = p_lokasi_id
      AND r.kegiatan_id IS NOT DISTINCT FROM p_kegiatan_id
      AND (p_dari IS NULL OR r.waktu >= p_dari)
      AND (p_sampai IS NULL OR r.waktu < p_sampai)
    ORDER BY r.waktu, r.id;
$$;

-- =============================================================================
-- CHECKLIST HARIAN
-- =============================================================================
-- Aksi untuk jenis lokasi tersebut pada level yang TEPAT sama dengan p_level (bukan kumulatif),
-- digabung (LEFT JOIN) dengan status centang pada p_tanggal. Urut urutan.
-- dicentang_oleh = NAMA pengguna (bukan id).
CREATE FUNCTION st_select_checklist_harian(p_lokasi_id integer, p_tanggal date, p_level smallint)
RETURNS TABLE (aksi_id integer, teks text, sumber text, urutan integer, selesai boolean,
               dicentang_oleh text, waktu_centang timestamp)
LANGUAGE sql STABLE AS
$$
    SELECT a.id, a.teks, a.sumber, a.urutan, COALESCE(c.selesai, false), u.nama, c.waktu_centang
    FROM lokasi l
    JOIN aksi_rekomendasi a ON a.jenis_lokasi = l.jenis AND a.level = p_level
    LEFT JOIN checklist_aksi c ON c.lokasi_id = l.id AND c.tanggal = p_tanggal AND c.aksi_id = a.id
    LEFT JOIN pengguna u ON u.id = c.dicentang_oleh
    WHERE l.id = p_lokasi_id
    ORDER BY a.urutan, a.id;
$$;

-- Upsert centang. p_selesai = true: catat pengguna dan waktu sekarang (WIB);
-- false: kosongkan keduanya. Aksi harus bertipe sama dengan jenis lokasi (kalau tidak: 22023).
-- Lokasi/aksi tidak ada -> 23503. Mengembalikan 1.
CREATE FUNCTION st_centang_aksi(
    p_lokasi_id integer, p_tanggal date, p_aksi_id integer, p_selesai boolean, p_pengguna_id integer
) RETURNS integer LANGUAGE plpgsql AS
$$
DECLARE
    v_jenis_lokasi text;
    v_jenis_aksi   text;
BEGIN
    SELECT jenis INTO v_jenis_lokasi FROM lokasi WHERE id = p_lokasi_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Lokasi % tidak ditemukan', p_lokasi_id USING ERRCODE = '23503';
    END IF;
    SELECT jenis_lokasi INTO v_jenis_aksi FROM aksi_rekomendasi WHERE id = p_aksi_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Aksi % tidak ditemukan', p_aksi_id USING ERRCODE = '23503';
    END IF;
    IF v_jenis_aksi <> v_jenis_lokasi THEN
        RAISE EXCEPTION 'Aksi % (jenis %) tidak berlaku untuk lokasi % (jenis %)',
            p_aksi_id, v_jenis_aksi, p_lokasi_id, v_jenis_lokasi USING ERRCODE = '22023';
    END IF;

    INSERT INTO checklist_aksi (lokasi_id, tanggal, aksi_id, selesai, dicentang_oleh, waktu_centang)
    VALUES (p_lokasi_id, p_tanggal, p_aksi_id, p_selesai,
            CASE WHEN p_selesai THEN p_pengguna_id END,
            CASE WHEN p_selesai THEN fn_sekarang_wib() END)
    ON CONFLICT (lokasi_id, tanggal, aksi_id) DO UPDATE
       SET selesai        = EXCLUDED.selesai,
           dicentang_oleh = EXCLUDED.dicentang_oleh,
           waktu_centang  = EXCLUDED.waktu_centang;
    RETURN 1;
END
$$;

-- =============================================================================
-- REFERENSI (read-only)
-- =============================================================================
CREATE FUNCTION st_select_ambang_risiko()
RETURNS TABLE (level smallint, nama text, hi_min_c double precision, hi_max_c double precision, warna_hex text)
LANGUAGE sql STABLE AS
$$
    SELECT a.level, a.nama, a.hi_min_c, a.hi_max_c, a.warna_hex FROM ambang_risiko a ORDER BY a.level;
$$;

CREATE FUNCTION st_select_ambang_wbgt()
RETURNS TABLE (id integer, profil_peserta text, level smallint, wbgt_min_c double precision,
               wbgt_max_c double precision, aksi_singkat text)
LANGUAGE sql STABLE AS
$$
    SELECT w.id, w.profil_peserta, w.level, w.wbgt_min_c, w.wbgt_max_c, w.aksi_singkat
    FROM ambang_wbgt w ORDER BY w.profil_peserta, w.level;
$$;

-- Filter opsional (tanpa argumen = semua).
CREATE FUNCTION st_select_aksi_rekomendasi(p_jenis_lokasi text DEFAULT NULL, p_level smallint DEFAULT NULL)
RETURNS TABLE (id integer, jenis_lokasi text, level smallint, urutan integer, teks text, sumber text)
LANGUAGE sql STABLE AS
$$
    SELECT a.id, a.jenis_lokasi, a.level, a.urutan, a.teks, a.sumber
    FROM aksi_rekomendasi a
    WHERE (p_jenis_lokasi IS NULL OR a.jenis_lokasi = p_jenis_lokasi)
      AND (p_level IS NULL OR a.level = p_level)
    ORDER BY a.jenis_lokasi, a.level, a.urutan;
$$;

CREATE FUNCTION st_select_kota_referensi()
RETURNS TABLE (id integer, nama text, provinsi text, lat double precision, lon double precision)
LANGUAGE sql STABLE AS
$$
    SELECT k.id, k.nama, k.provinsi, k.lat, k.lon FROM kota_referensi k ORDER BY k.nama;
$$;

-- =============================================================================
-- LAPORAN
-- =============================================================================
-- Lihat header berkas ini untuk definisi lengkap. Selalu mengembalikan tepat satu baris.
CREATE FUNCTION fn_ringkasan_bulanan(p_lokasi_id integer, p_tahun integer, p_bulan integer)
RETURNS TABLE (hari_aman integer, hari_waspada integer, hari_sangat_waspada integer, hari_bahaya integer,
               hari_ekstrem integer, hari_tanpa_data integer, jumlah_insiden integer, orang_terdampak integer,
               kegiatan_dipindah integer, kegiatan_dibatalkan integer)
LANGUAGE plpgsql STABLE AS
$$
#variable_conflict use_column
DECLARE
    v_awal   date;
    v_akhir  date;
    v_hari   integer;
    v_lokasi integer;
BEGIN
    IF p_bulan IS NULL OR p_bulan NOT BETWEEN 1 AND 12 OR p_tahun IS NULL OR p_tahun NOT BETWEEN 1900 AND 9000 THEN
        RAISE EXCEPTION 'Tahun/bulan tidak valid: %-%', p_tahun, p_bulan USING ERRCODE = '22023';
    END IF;
    v_awal  := make_date(p_tahun, p_bulan, 1);
    v_akhir := (v_awal + interval '1 month')::date;
    v_hari  := v_akhir - v_awal;
    SELECT count(*)::integer INTO v_lokasi FROM lokasi WHERE p_lokasi_id IS NULL OR id = p_lokasi_id;

    RETURN QUERY
    WITH harian AS (
        SELECT r.lokasi_id, r.waktu::date AS tgl, max(r.level_efektif) AS lv
        FROM penilaian_risiko r
        WHERE r.metode = 'heat_index' AND r.kegiatan_id IS NULL
          AND (p_lokasi_id IS NULL OR r.lokasi_id = p_lokasi_id)
          AND r.waktu >= v_awal AND r.waktu < v_akhir
        GROUP BY r.lokasi_id, r.waktu::date
    ), lv AS (
        SELECT count(*) FILTER (WHERE h.lv = 0)::integer AS l0,
               count(*) FILTER (WHERE h.lv = 1)::integer AS l1,
               count(*) FILTER (WHERE h.lv = 2)::integer AS l2,
               count(*) FILTER (WHERE h.lv = 3)::integer AS l3,
               count(*) FILTER (WHERE h.lv = 4)::integer AS l4,
               count(*)::integer AS total
        FROM harian h
    ), ins AS (
        SELECT count(*)::integer AS n, COALESCE(sum(i.jumlah_orang), 0)::integer AS orang
        FROM insiden i
        WHERE (p_lokasi_id IS NULL OR i.lokasi_id = p_lokasi_id)
          AND i.waktu >= v_awal AND i.waktu < v_akhir
    ), keg AS (
        SELECT count(*) FILTER (WHERE g.status = 'dipindah')::integer AS dipindah,
               count(*) FILTER (WHERE g.status = 'dibatalkan')::integer AS dibatalkan
        FROM kegiatan g
        WHERE (p_lokasi_id IS NULL OR g.lokasi_id = p_lokasi_id)
          AND g.mulai >= v_awal AND g.mulai < v_akhir
    )
    SELECT lv.l0, lv.l1, lv.l2, lv.l3, lv.l4,
           GREATEST(v_hari * v_lokasi - lv.total, 0),
           ins.n, ins.orang, keg.dipindah, keg.dibatalkan
    FROM lv, ins, keg;
END
$$;

-- Jam pada p_tanggal dengan level_efektif >= p_level_min (penilaian heat_index umum, kegiatan_id NULL).
-- Satu baris per jam, urut waktu. jam = 0..23.
CREATE FUNCTION fn_jam_berbahaya(p_lokasi_id integer, p_tanggal date, p_level_min smallint DEFAULT 2)
RETURNS TABLE (waktu timestamp, jam integer, nilai_c double precision, level_efektif smallint)
LANGUAGE sql STABLE AS
$$
    SELECT r.waktu, extract(hour FROM r.waktu)::integer, max(r.nilai_c), max(r.level_efektif)
    FROM penilaian_risiko r
    WHERE r.lokasi_id = p_lokasi_id
      AND r.metode = 'heat_index' AND r.kegiatan_id IS NULL
      AND r.waktu >= p_tanggal AND r.waktu < p_tanggal + 1
    GROUP BY r.waktu
    HAVING max(r.level_efektif) >= p_level_min
    ORDER BY r.waktu;
$$;

-- Komentar dokumentasi singkat
COMMENT ON FUNCTION fn_ringkasan_bulanan(integer, integer, integer) IS 'Ringkasan bulanan satu baris: hari per level (level efektif tertinggi harian), insiden, kegiatan dipindah/dibatalkan.';
COMMENT ON FUNCTION fn_jam_berbahaya(integer, date, smallint) IS 'Jam pada satu tanggal dengan level_efektif >= p_level_min.';
COMMENT ON FUNCTION st_simpan_penilaian(integer, integer, timestamp[], text[], double precision[], smallint[], smallint[]) IS 'Simpan massal penilaian_risiko (upsert atomik per lokasi, kegiatan, waktu, metode; aman bersamaan).';
COMMENT ON FUNCTION st_upsert_pembacaan_cuaca(integer, timestamp[], double precision[], double precision[], double precision[], double precision[], double precision[]) IS 'Upsert massal cache cuaca (ON CONFLICT lokasi_id, waktu).';
