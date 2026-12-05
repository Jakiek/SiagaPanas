-- =============================================================================
-- SiagaPanas: uji database (setara uji_rls.sql SunSaver).
-- Jalankan setelah setup.sql, functions.sql, seed.sql:
--   psql -U postgres -d siagapanas -v ON_ERROR_STOP=1 -f database/tests/uji_db.sql
-- Seluruh uji berjalan di satu transaksi yang di-ROLLBACK, jadi data seed tidak berubah.
-- Setiap pelanggaran ASSERT/galat menghentikan skrip dengan kode keluar bukan nol.
-- =============================================================================
\set ON_ERROR_STOP on
SET client_encoding = 'UTF8';

BEGIN;

-- Pembantu: pastikan sebuah pernyataan SQL gagal dengan SQLSTATE tertentu.
CREATE FUNCTION pg_temp.harap_galat(p_sql text, p_state text, p_label text) RETURNS void
LANGUAGE plpgsql AS
$$
BEGIN
    BEGIN
        EXECUTE p_sql;
    EXCEPTION WHEN OTHERS THEN
        IF SQLSTATE = p_state THEN
            RETURN;
        END IF;
        RAISE EXCEPTION 'uji "%": SQLSTATE % (diharapkan %): %', p_label, SQLSTATE, p_state, SQLERRM;
    END;
    RAISE EXCEPTION 'uji "%": tidak ada galat (diharapkan SQLSTATE %)', p_label, p_state;
END
$$;

-- -----------------------------------------------------------------------------
-- 1. Struktur dan data seed
-- -----------------------------------------------------------------------------
DO $$
DECLARE r record; n integer;
BEGIN
    -- 12 tabel, semuanya punya COMMENT
    SELECT count(*) INTO n FROM pg_class c JOIN pg_namespace s ON s.oid = c.relnamespace
    WHERE s.nspname = 'public' AND c.relkind = 'r';
    ASSERT n = 12, format('jumlah tabel harus 12, ternyata %s', n);
    FOR r IN SELECT c.relname FROM pg_class c JOIN pg_namespace s ON s.oid = c.relnamespace
             WHERE s.nspname = 'public' AND c.relkind = 'r' LOOP
        ASSERT obj_description(('public.' || r.relname)::regclass, 'pg_class') IS NOT NULL,
               format('tabel %s tanpa COMMENT', r.relname);
    END LOOP;

    -- index wajib
    FOR r IN SELECT unnest(ARRAY['ix_pembacaan_cuaca_lokasi_waktu','ix_penilaian_risiko_lokasi_waktu',
                                 'ix_insiden_lokasi_waktu','ix_kegiatan_lokasi_mulai','ux_penilaian_risiko']) AS nama LOOP
        ASSERT EXISTS (SELECT 1 FROM pg_indexes WHERE schemaname = 'public' AND indexname = r.nama),
               format('index %s tidak ada', r.nama);
    END LOOP;

    -- seed
    ASSERT (SELECT count(*) FROM ambang_risiko) = 5, 'ambang_risiko harus 5 baris';
    ASSERT (SELECT hi_max_c FROM ambang_risiko WHERE level = 0) = 26.7, 'batas level 0';
    ASSERT (SELECT hi_min_c FROM ambang_risiko WHERE level = 4) = 51.7, 'batas level 4';
    ASSERT (SELECT warna_hex FROM ambang_risiko WHERE level = 4) = '#6A1B9A', 'warna level 4';
    ASSERT (SELECT count(*) FROM ambang_risiko a JOIN ambang_risiko b ON b.level = a.level + 1
            WHERE a.hi_max_c IS DISTINCT FROM b.hi_min_c) = 0, 'batas antar level harus bersambung';
    ASSERT (SELECT count(*) FROM pengguna WHERE username IN ('admin', 'petugas')) = 2, 'akun demo';
    ASSERT (SELECT count(*) FROM pengguna WHERE password_hash ~ '^pbkdf2-sha256\$100000\$[A-Za-z0-9+/]+=*\$[A-Za-z0-9+/]+=*$') = 2,
           'format hash akun demo';
    ASSERT (SELECT count(*) FROM lokasi) = 3, 'seed harus 3 lokasi';
    ASSERT (SELECT count(DISTINCT jenis) FROM lokasi) = 3, 'seed: sekolah, puskesmas, olahraga';
    ASSERT (SELECT count(*) FROM pembacaan_cuaca) = 576, 'cuaca contoh: 3 lokasi x 8 hari x 24 jam';
    ASSERT (SELECT count(*) FROM kota_referensi) = 12, 'kota_referensi harus 12';
    ASSERT (SELECT count(*) FROM ambang_wbgt) = 10, 'ambang_wbgt harus 10 baris (2 profil x 5 level)';
    FOR r IN SELECT p AS profil FROM unnest(ARRAY['terlatih','belum_terlatih']) AS p LOOP
        -- level 0..4 masing-masing tepat sekali
        ASSERT (SELECT array_agg(level ORDER BY level) FROM ambang_wbgt WHERE profil_peserta = r.profil) = ARRAY[0,1,2,3,4]::smallint[],
               format('ambang_wbgt %s: level harus 0..4 sekali masing-masing', r.profil);
        -- baris pertama min = 0, terakhir max NULL, band bersambung: min berikutnya = max sebelumnya + 0,1
        ASSERT (SELECT wbgt_min_c FROM ambang_wbgt WHERE profil_peserta = r.profil AND level = 0) = 0, format('%s: min level 0 = 0', r.profil);
        ASSERT (SELECT wbgt_max_c FROM ambang_wbgt WHERE profil_peserta = r.profil AND level = 4) IS NULL, format('%s: max level 4 NULL', r.profil);
        ASSERT (SELECT count(*) FROM ambang_wbgt a JOIN ambang_wbgt b ON b.profil_peserta = a.profil_peserta AND b.level = a.level + 1
                WHERE a.profil_peserta = r.profil AND round((b.wbgt_min_c - a.wbgt_max_c)::numeric, 1) <> 0.1) = 0,
               format('ambang_wbgt %s: band tidak bersambung (min berikutnya = max sebelumnya + 0,1)', r.profil);
        ASSERT (SELECT count(*) FROM ambang_wbgt WHERE profil_peserta = r.profil AND level < 4 AND wbgt_max_c IS NULL) = 0,
               format('%s: hanya band terakhir yang terbuka', r.profil);
    END LOOP;
    -- nilai persis dari ACSM 2023 Tabel 7 Kategori 3 (docs/riset/wbgt-acsm-2023.md)
    ASSERT (SELECT array_agg(wbgt_min_c ORDER BY level) FROM ambang_wbgt WHERE profil_peserta = 'belum_terlatih') = ARRAY[0, 18.4, 25.7, 27.9, 30.1]::double precision[], 'batas bawah belum_terlatih';
    ASSERT (SELECT array_agg(wbgt_min_c ORDER BY level) FROM ambang_wbgt WHERE profil_peserta = 'terlatih') = ARRAY[0, 25.7, 27.9, 30.1, 32.3]::double precision[], 'batas bawah terlatih';
    ASSERT (SELECT max(char_length(aksi_singkat)) FROM ambang_wbgt) <= 60, 'aksi_singkat <= 60 karakter';
    ASSERT (SELECT count(*) FROM aksi_rekomendasi WHERE level = 0) = 0, 'level 0 tanpa aksi';
    ASSERT (SELECT count(*) FROM aksi_rekomendasi) = 51, 'aksi_rekomendasi: 51 baris dari file riset';
    ASSERT (SELECT count(*) FROM insiden) >= 2, 'insiden contoh';
    ASSERT (SELECT count(*) FROM checklist_aksi) >= 1, 'checklist contoh';
    -- aksi untuk setiap jenis lokasi x level 1..4
    ASSERT (SELECT count(*) FROM (SELECT DISTINCT jenis_lokasi, level FROM aksi_rekomendasi WHERE level BETWEEN 1 AND 4) x) = 16,
           'aksi_rekomendasi harus mencakup 4 jenis x level 1-4';
    -- kegiatan demo besok
    ASSERT EXISTS (SELECT 1 FROM kegiatan WHERE nama = 'Upacara Bendera' AND mulai = fn_hari_ini_wib() + 1 + time '10:00'
                   AND selesai = fn_hari_ini_wib() + 1 + time '12:00' AND luar_ruang AND intensitas = 'sedang'
                   AND jenis_olahraga IS NULL), 'upacara demo';
    ASSERT EXISTS (SELECT 1 FROM kegiatan WHERE jenis_olahraga = 'lari' AND profil_peserta = 'belum_terlatih'
                   AND jumlah_peserta = 150 AND mulai = fn_hari_ini_wib() + 1 + time '15:00'), 'fun run demo';
    ASSERT EXISTS (SELECT 1 FROM kegiatan WHERE NOT luar_ruang AND mulai::date = fn_hari_ini_wib() + 1), 'kegiatan dalam ruang demo';
    -- kontrak: kota/lokasi dalam rentang
    ASSERT (SELECT count(*) FROM kegiatan WHERE (jenis_olahraga IS NULL) <> (profil_peserta IS NULL)) = 0, 'invarian olahraga';
    RAISE NOTICE 'uji 1 (struktur + seed): lulus';
END
$$;

-- -----------------------------------------------------------------------------
-- 2. Fixture bersama (dibuat lewat fungsi st_insert_*, sekaligus menguji nilai kembaliannya)
-- -----------------------------------------------------------------------------
CREATE TEMP TABLE uji_id (kunci text PRIMARY KEY, nilai integer NOT NULL);

DO $$
DECLARE v_u integer; v_l integer; v_k integer; v_i integer;
BEGIN
    v_u := st_insert_pengguna('uji_user', 'pbkdf2-sha256$100000$AAAA$BBBB', 'Pengguna Uji', 'petugas');
    ASSERT v_u > 0, 'st_insert_pengguna harus mengembalikan id';
    v_l := st_insert_lokasi('Lokasi Uji', 'sekolah', 'Jl. Uji', -7.78, 110.37, v_u);
    ASSERT v_l > 0, 'st_insert_lokasi harus mengembalikan id';
    v_k := st_insert_kegiatan(v_l, 'Kegiatan Uji', timestamp '2030-01-10 09:00', timestamp '2030-01-10 11:00',
                              'sedang', true);
    ASSERT v_k > 0, 'st_insert_kegiatan harus mengembalikan id';
    v_i := st_insert_insiden(v_l, timestamp '2030-01-10 10:00', 'pingsan', 1, 'Uji', v_u);
    ASSERT v_i > 0, 'st_insert_insiden harus mengembalikan id';
    INSERT INTO uji_id VALUES ('pengguna', v_u), ('lokasi', v_l), ('kegiatan', v_k), ('insiden', v_i);
END
$$;

CREATE FUNCTION pg_temp.id(p_kunci text) RETURNS integer LANGUAGE sql STABLE AS
$$ SELECT nilai FROM uji_id WHERE kunci = p_kunci $$;

-- -----------------------------------------------------------------------------
-- 3. Setiap CHECK menolak data buruk (SQLSTATE 23514), FK 23503, NOT NULL 23502
-- -----------------------------------------------------------------------------
DO $$
DECLARE l integer := pg_temp.id('lokasi');
BEGIN
    PERFORM pg_temp.harap_galat($q$INSERT INTO pengguna(username,password_hash,nama,peran) VALUES ('uji_peran','h','n','superadmin')$q$, '23514', 'peran buruk');
    PERFORM pg_temp.harap_galat($q$INSERT INTO pengguna(username,password_hash,nama,peran) VALUES ('','h','n','admin')$q$, '23514', 'username kosong');
    -- aturan username sama dengan Core: ^[a-z0-9_.]{3,30}$
    PERFORM pg_temp.harap_galat($q$INSERT INTO pengguna(username,password_hash,nama,peran) VALUES ('ab','h','n','admin')$q$, '23514', 'username 2 karakter');
    PERFORM pg_temp.harap_galat($q$INSERT INTO pengguna(username,password_hash,nama,peran) VALUES ('a2345678901234567890123456789012','h','n','admin')$q$, '23514', 'username 32 karakter');
    PERFORM pg_temp.harap_galat($q$INSERT INTO pengguna(username,password_hash,nama,peran) VALUES ('a23456789012345678901234567890x','h','n','admin')$q$, '23514', 'username 31 karakter');
    PERFORM pg_temp.harap_galat($q$INSERT INTO pengguna(username,password_hash,nama,peran) VALUES ('Budi','h','n','admin')$q$, '23514', 'username huruf besar');
    PERFORM pg_temp.harap_galat($q$INSERT INTO pengguna(username,password_hash,nama,peran) VALUES ('bu di','h','n','admin')$q$, '23514', 'username spasi');
    PERFORM pg_temp.harap_galat($q$INSERT INTO pengguna(username,password_hash,nama,peran) VALUES ('budi-s','h','n','admin')$q$, '23514', 'username tanda hubung');
    PERFORM pg_temp.harap_galat($q$INSERT INTO pengguna(username,password_hash,nama,peran) VALUES (E'budi\n','h','n','admin')$q$, '23514', 'username baris baru di akhir');
    INSERT INTO pengguna(username,password_hash,nama,peran) VALUES ('abc','h','n','admin'), ('a2345678901234567890123456789a','h','n','admin'), ('a.b_c9','h','n','admin');
    -- pengguna.nama 1-80 (sama dengan Pengguna.Nama di Core)
    PERFORM pg_temp.harap_galat($q$INSERT INTO pengguna(username,password_hash,nama,peran) VALUES ('uji_nama0','h','   ','admin')$q$, '23514', 'nama pengguna kosong');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO pengguna(username,password_hash,nama,peran) VALUES ('uji_nama81','h',%L,'admin')$q$, repeat('x', 81)), '23514', 'nama pengguna 81 karakter');
    INSERT INTO pengguna(username,password_hash,nama,peran) VALUES ('uji_nama80','h',repeat('x', 80),'admin');   -- batas persis diterima
    PERFORM pg_temp.harap_galat($q$INSERT INTO lokasi(nama,jenis,lat,lon) VALUES ('A','kantor',0,0)$q$, '23514', 'jenis lokasi buruk');
    PERFORM pg_temp.harap_galat($q$INSERT INTO lokasi(nama,jenis,lat,lon) VALUES ('A','sekolah',90.0001,0)$q$, '23514', 'lat > 90');
    PERFORM pg_temp.harap_galat($q$INSERT INTO lokasi(nama,jenis,lat,lon) VALUES ('A','sekolah',-91,0)$q$, '23514', 'lat < -90');
    PERFORM pg_temp.harap_galat($q$INSERT INTO lokasi(nama,jenis,lat,lon) VALUES ('A','sekolah',0,180.5)$q$, '23514', 'lon > 180');
    PERFORM pg_temp.harap_galat($q$INSERT INTO lokasi(nama,jenis,lat,lon) VALUES ('A','sekolah',0,-181)$q$, '23514', 'lon < -180');
    PERFORM pg_temp.harap_galat($q$INSERT INTO lokasi(nama,jenis,lat,lon) VALUES ('   ','sekolah',0,0)$q$, '23514', 'nama lokasi kosong');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO lokasi(nama,jenis,lat,lon) VALUES (%L,'sekolah',0,0)$q$, repeat('x', 81)), '23514', 'nama lokasi > 80');
    PERFORM st_insert_lokasi(repeat('x', 80), 'sekolah', NULL, 90, 180);   -- batas persis diterima
    PERFORM st_insert_lokasi('Batas', 'olahraga', NULL, -90, -180);
    PERFORM pg_temp.harap_galat('INSERT INTO lokasi(nama,jenis,lat,lon) VALUES (NULL,''sekolah'',0,0)', '23502', 'nama lokasi NULL');

    PERFORM pg_temp.harap_galat(format($q$INSERT INTO kelompok_rentan(lokasi_id,kategori,jumlah) VALUES (%s,'balita',1)$q$, l), '23514', 'kategori buruk');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO kelompok_rentan(lokasi_id,kategori,jumlah) VALUES (%s,'anak',-1)$q$, l), '23514', 'jumlah negatif');
    PERFORM pg_temp.harap_galat($q$INSERT INTO kelompok_rentan(lokasi_id,kategori,jumlah) VALUES (999999999,'anak',1)$q$, '23503', 'FK lokasi kelompok');

    PERFORM pg_temp.harap_galat(format($q$INSERT INTO kegiatan(lokasi_id,nama,mulai,selesai,intensitas) VALUES (%s,'K','2030-01-01 10:00','2030-01-01 10:00','sedang')$q$, l), '23514', 'selesai = mulai');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO kegiatan(lokasi_id,nama,mulai,selesai,intensitas) VALUES (%s,'K','2030-01-01 10:00','2030-01-01 09:00','sedang')$q$, l), '23514', 'selesai < mulai');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO kegiatan(lokasi_id,nama,mulai,selesai,intensitas) VALUES (%s,'K','2030-01-01 10:00','2030-01-01 11:00','ekstrem')$q$, l), '23514', 'intensitas buruk');
    -- kegiatan.nama 1-100 (sama dengan Kegiatan.Nama di Core)
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO kegiatan(lokasi_id,nama,mulai,selesai) VALUES (%s,'   ','2030-01-01 10:00','2030-01-01 11:00')$q$, l), '23514', 'nama kegiatan kosong');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO kegiatan(lokasi_id,nama,mulai,selesai) VALUES (%s,%L,'2030-01-01 10:00','2030-01-01 11:00')$q$, l, repeat('x', 101)), '23514', 'nama kegiatan 101 karakter');
    INSERT INTO kegiatan(lokasi_id,nama,mulai,selesai) VALUES (l, repeat('x', 100), '2030-01-01 10:00', '2030-01-01 11:00');   -- batas persis diterima
    -- durasi paling lama 12 jam (sama dengan Kegiatan.DurasiMaksimalJam)
    INSERT INTO kegiatan(lokasi_id,nama,mulai,selesai) VALUES (l, 'Tepat 12 jam', '2030-01-01 00:00', '2030-01-01 12:00');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO kegiatan(lokasi_id,nama,mulai,selesai) VALUES (%s,'K','2030-01-01 00:00','2030-01-01 12:00:01')$q$, l), '23514', 'durasi 12 jam lebih 1 detik');
    PERFORM pg_temp.harap_galat(format($q$SELECT st_update_kegiatan(%s,%s,'x','2030-06-01 00:00','2030-06-02 00:00','sedang',true,NULL,NULL,0,'terjadwal')$q$, pg_temp.id('kegiatan'), l), '23514', 'update kegiatan durasi 24 jam');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO kegiatan(lokasi_id,nama,mulai,selesai,jenis_olahraga,profil_peserta) VALUES (%s,'K','2030-01-01 10:00','2030-01-01 11:00','renang','terlatih')$q$, l), '23514', 'jenis olahraga buruk');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO kegiatan(lokasi_id,nama,mulai,selesai,jenis_olahraga,profil_peserta) VALUES (%s,'K','2030-01-01 10:00','2030-01-01 11:00','lari','pemula')$q$, l), '23514', 'profil buruk');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO kegiatan(lokasi_id,nama,mulai,selesai,jenis_olahraga) VALUES (%s,'K','2030-01-01 10:00','2030-01-01 11:00','lari')$q$, l), '23514', 'olahraga tanpa profil');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO kegiatan(lokasi_id,nama,mulai,selesai,profil_peserta) VALUES (%s,'K','2030-01-01 10:00','2030-01-01 11:00','terlatih')$q$, l), '23514', 'profil tanpa jenis olahraga');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO kegiatan(lokasi_id,nama,mulai,selesai,jumlah_peserta) VALUES (%s,'K','2030-01-01 10:00','2030-01-01 11:00',-5)$q$, l), '23514', 'jumlah peserta negatif');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO kegiatan(lokasi_id,nama,mulai,selesai,status) VALUES (%s,'K','2030-01-01 10:00','2030-01-01 11:00','ditunda')$q$, l), '23514', 'status buruk');

    PERFORM pg_temp.harap_galat(format($q$INSERT INTO pembacaan_cuaca(lokasi_id,waktu,suhu_c,kelembapan) VALUES (%s,'2030-01-01 10:00',30,101)$q$, l), '23514', 'kelembapan 101');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO pembacaan_cuaca(lokasi_id,waktu,suhu_c,kelembapan) VALUES (%s,'2030-01-01 10:00',30,-0.1)$q$, l), '23514', 'kelembapan < 0');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO pembacaan_cuaca(lokasi_id,waktu,suhu_c,kelembapan,indeks_uv) VALUES (%s,'2030-01-01 10:00',30,50,-1)$q$, l), '23514', 'uv negatif');
    INSERT INTO pembacaan_cuaca(lokasi_id,waktu,suhu_c,kelembapan) VALUES (l,'2030-02-01 00:00',30,0), (l,'2030-02-01 01:00',30,100);   -- batas diterima
    -- suhu_c -50..70 (sama dengan PembacaanCuaca di Core)
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO pembacaan_cuaca(lokasi_id,waktu,suhu_c,kelembapan) VALUES (%s,'2030-02-02 10:00',70.1,50)$q$, l), '23514', 'suhu > 70');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO pembacaan_cuaca(lokasi_id,waktu,suhu_c,kelembapan) VALUES (%s,'2030-02-02 10:00',-50.1,50)$q$, l), '23514', 'suhu < -50');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO pembacaan_cuaca(lokasi_id,waktu,suhu_c,kelembapan) VALUES (%s,'2030-02-02 10:00',9999,50)$q$, l), '23514', 'suhu 9999');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO pembacaan_cuaca(lokasi_id,waktu,suhu_c,kelembapan) VALUES (%s,'2030-02-02 10:00','NaN',50)$q$, l), '23514', 'suhu NaN');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO pembacaan_cuaca(lokasi_id,waktu,suhu_c,kelembapan) VALUES (%s,'2030-02-02 10:00','Infinity',50)$q$, l), '23514', 'suhu Infinity');
    INSERT INTO pembacaan_cuaca(lokasi_id,waktu,suhu_c,kelembapan) VALUES (l,'2030-02-03 00:00',70,50), (l,'2030-02-03 01:00',-50,50);   -- batas diterima
    -- suhu_semu_c dan indeks_uv opsional tetapi harus hingga
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO pembacaan_cuaca(lokasi_id,waktu,suhu_c,kelembapan,suhu_semu_c) VALUES (%s,'2030-02-02 10:00',30,50,'NaN')$q$, l), '23514', 'suhu semu NaN');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO pembacaan_cuaca(lokasi_id,waktu,suhu_c,kelembapan,suhu_semu_c) VALUES (%s,'2030-02-02 10:00',30,50,'-Infinity')$q$, l), '23514', 'suhu semu -Infinity');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO pembacaan_cuaca(lokasi_id,waktu,suhu_c,kelembapan,indeks_uv) VALUES (%s,'2030-02-02 10:00',30,50,'Infinity')$q$, l), '23514', 'uv Infinity');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO pembacaan_cuaca(lokasi_id,waktu,suhu_c,kelembapan,indeks_uv) VALUES (%s,'2030-02-02 10:00',30,50,'NaN')$q$, l), '23514', 'uv NaN');
    INSERT INTO pembacaan_cuaca(lokasi_id,waktu,suhu_c,kelembapan,suhu_semu_c,indeks_uv) VALUES (l,'2030-02-03 02:00',30,50,45.5,0);   -- hingga diterima

    PERFORM pg_temp.harap_galat(format($q$INSERT INTO penilaian_risiko(lokasi_id,waktu,metode,nilai_c,level_dasar,level_efektif) VALUES (%s,'2030-01-01 10:00','heat_index',30,5,5)$q$, l), '23514', 'level 5');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO penilaian_risiko(lokasi_id,waktu,metode,nilai_c,level_dasar,level_efektif) VALUES (%s,'2030-01-01 10:00','heat_index',30,-1,0)$q$, l), '23514', 'level -1');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO penilaian_risiko(lokasi_id,waktu,metode,nilai_c,level_dasar,level_efektif) VALUES (%s,'2030-01-01 10:00','heat_index',30,3,2)$q$, l), '23514', 'efektif < dasar');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO penilaian_risiko(lokasi_id,waktu,metode,nilai_c,level_dasar,level_efektif) VALUES (%s,'2030-01-01 10:00','utci',30,1,1)$q$, l), '23514', 'metode buruk');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO penilaian_risiko(lokasi_id,kegiatan_id,waktu,metode,nilai_c,level_dasar,level_efektif) VALUES (%s,999999999,'2030-01-01 10:00','wbgt',30,1,1)$q$, l), '23503', 'FK kegiatan');

    PERFORM pg_temp.harap_galat(format($q$INSERT INTO insiden(lokasi_id,waktu,kategori,jumlah_orang) VALUES (%s,'2030-01-01 10:00','pingsan',0)$q$, l), '23514', 'jumlah_orang 0');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO insiden(lokasi_id,waktu,kategori,jumlah_orang) VALUES (%s,'2030-01-01 10:00','keracunan',1)$q$, l), '23514', 'kategori insiden buruk');
    -- insiden.tindakan paling banyak 500 karakter (sama dengan Insiden.TindakanMaksimal)
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO insiden(lokasi_id,waktu,kategori,jumlah_orang,tindakan) VALUES (%s,'2030-01-01 10:00','pingsan',1,%L)$q$, l, repeat('x', 501)), '23514', 'tindakan 501 karakter');
    PERFORM pg_temp.harap_galat(format($q$SELECT st_insert_insiden(%s,'2030-01-01 10:00','pingsan',1,%L)$q$, l, repeat('x', 501)), '23514', 'tindakan 501 lewat fungsi');
    INSERT INTO insiden(lokasi_id,waktu,kategori,jumlah_orang,tindakan) VALUES (l,'2030-01-02 10:00','pingsan',1,repeat('x', 500)), (l,'2030-01-02 11:00','pingsan',1,NULL);   -- batas diterima
    PERFORM pg_temp.harap_galat($q$INSERT INTO insiden(lokasi_id,waktu,kategori,jumlah_orang) VALUES (999999999,'2030-01-01 10:00','pingsan',1)$q$, '23503', 'FK lokasi insiden');

    PERFORM pg_temp.harap_galat($q$INSERT INTO ambang_risiko(level,nama,warna_hex) VALUES (5,'X','#000000')$q$, '23514', 'ambang level 5');
    PERFORM pg_temp.harap_galat($q$UPDATE ambang_risiko SET warna_hex = 'merah' WHERE level = 0$q$, '23514', 'warna buruk');
    PERFORM pg_temp.harap_galat($q$INSERT INTO ambang_wbgt(profil_peserta,level,wbgt_min_c,aksi_singkat) VALUES ('pemula',1,0,'x')$q$, '23514', 'profil wbgt buruk');
    PERFORM pg_temp.harap_galat($q$INSERT INTO ambang_wbgt(profil_peserta,level,wbgt_min_c,aksi_singkat) VALUES ('terlatih',9,0,'x')$q$, '23503', 'FK level wbgt');
    PERFORM pg_temp.harap_galat($q$UPDATE ambang_wbgt SET wbgt_max_c = wbgt_min_c - 0.1 WHERE profil_peserta = 'terlatih' AND level = 1$q$, '23514', 'wbgt max < min');
    PERFORM pg_temp.harap_galat($q$UPDATE ambang_wbgt SET aksi_singkat = repeat('x', 61) WHERE profil_peserta = 'terlatih' AND level = 1$q$, '23514', 'aksi_singkat > 60');
    PERFORM pg_temp.harap_galat($q$UPDATE ambang_wbgt SET wbgt_min_c = NULL WHERE profil_peserta = 'terlatih' AND level = 1$q$, '23502', 'wbgt min NULL');
    PERFORM pg_temp.harap_galat($q$INSERT INTO aksi_rekomendasi(jenis_lokasi,level,urutan,teks) VALUES ('kantor',1,1,'x')$q$, '23514', 'jenis aksi buruk');
    PERFORM pg_temp.harap_galat($q$INSERT INTO aksi_rekomendasi(jenis_lokasi,level,urutan,teks) VALUES ('sekolah',9,1,'x')$q$, '23503', 'FK level aksi');
    PERFORM pg_temp.harap_galat($q$INSERT INTO kota_referensi(nama,provinsi,lat,lon) VALUES ('Z','P',91,0)$q$, '23514', 'lat kota');
    PERFORM pg_temp.harap_galat($q$INSERT INTO kota_referensi(nama,provinsi,lat,lon) VALUES ('Z','P',0,181)$q$, '23514', 'lon kota');
    RAISE NOTICE 'uji 3 (CHECK/FK/NOT NULL): lulus';
END
$$;

-- -----------------------------------------------------------------------------
-- 4. UNIQUE
-- -----------------------------------------------------------------------------
DO $$
DECLARE l integer := pg_temp.id('lokasi'); a integer;
BEGIN
    PERFORM pg_temp.harap_galat($q$SELECT st_insert_pengguna('uji_user','h','n','admin')$q$, '23505', 'username ganda');
    PERFORM pg_temp.harap_galat($q$SELECT st_insert_pengguna('admin','h','n','admin')$q$, '23505', 'username admin ganda');

    INSERT INTO kelompok_rentan(lokasi_id,kategori,jumlah) VALUES (l,'anak',10);
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO kelompok_rentan(lokasi_id,kategori,jumlah) VALUES (%s,'anak',5)$q$, l), '23505', 'kelompok_rentan (lokasi,kategori) ganda');
    INSERT INTO kelompok_rentan(lokasi_id,kategori,jumlah) VALUES (l,'lansia',5);   -- kategori lain boleh

    INSERT INTO pembacaan_cuaca(lokasi_id,waktu,suhu_c,kelembapan) VALUES (l,'2030-03-01 10:00',30,50);
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO pembacaan_cuaca(lokasi_id,waktu,suhu_c,kelembapan) VALUES (%s,'2030-03-01 10:00',31,51)$q$, l), '23505', 'pembacaan (lokasi,waktu) ganda');

    SELECT id INTO a FROM aksi_rekomendasi WHERE jenis_lokasi = 'sekolah' AND level = 1 ORDER BY urutan LIMIT 1;
    INSERT INTO checklist_aksi(lokasi_id,tanggal,aksi_id) VALUES (l,'2030-03-01',a);
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO checklist_aksi(lokasi_id,tanggal,aksi_id) VALUES (%s,'2030-03-01',%s)$q$, l, a), '23505', 'checklist ganda');
    PERFORM pg_temp.harap_galat($q$INSERT INTO ambang_wbgt(profil_peserta,level,wbgt_min_c,aksi_singkat) VALUES ('terlatih',0,0,'x')$q$, '23505', 'ambang_wbgt (profil,level) ganda');
    PERFORM pg_temp.harap_galat($q$INSERT INTO aksi_rekomendasi(jenis_lokasi,level,urutan,teks) VALUES ('sekolah',1,1,'x')$q$, '23505', 'aksi (jenis,level,urutan) ganda');
    RAISE NOTICE 'uji 4 (UNIQUE): lulus';
END
$$;

-- -----------------------------------------------------------------------------
-- 5. CASCADE dan SET NULL
-- -----------------------------------------------------------------------------
DO $$
DECLARE u integer; l integer; k integer; a integer; n integer;
BEGIN
    u := st_insert_pengguna('uji_cascade', 'h', 'Cascade', 'petugas');
    l := st_insert_lokasi('Lokasi Cascade', 'puskesmas', NULL, -7.8, 110.4, u);
    k := st_insert_kegiatan(l, 'K cascade', '2030-05-01 09:00', '2030-05-01 10:00', 'ringan', false);
    SELECT id INTO a FROM aksi_rekomendasi WHERE jenis_lokasi = 'puskesmas' AND level = 2 ORDER BY urutan LIMIT 1;
    PERFORM st_simpan_kelompok_rentan(l, ARRAY['lansia'], ARRAY[3]);
    PERFORM st_upsert_pembacaan_cuaca(l, ARRAY['2030-05-01 09:00'::timestamp], ARRAY[30.0], ARRAY[60.0]);
    INSERT INTO penilaian_risiko(lokasi_id,kegiatan_id,waktu,metode,nilai_c,level_dasar,level_efektif)
        VALUES (l, k, '2030-05-01 09:00', 'heat_index', 33, 2, 3);
    PERFORM st_centang_aksi(l, DATE '2030-05-01', a, true, u);
    PERFORM st_insert_insiden(l, '2030-05-01 09:30', 'dehidrasi', 2, NULL, u);

    -- hapus pengguna: referensi menjadi NULL, data tidak ikut terhapus
    ASSERT st_delete_pengguna(u) = 1, 'hapus pengguna harus mengembalikan 1';
    ASSERT (SELECT dibuat_oleh FROM lokasi WHERE id = l) IS NULL, 'lokasi.dibuat_oleh harus NULL';
    ASSERT (SELECT dicatat_oleh FROM insiden WHERE lokasi_id = l) IS NULL, 'insiden.dicatat_oleh harus NULL';
    ASSERT (SELECT dicentang_oleh FROM checklist_aksi WHERE lokasi_id = l) IS NULL, 'checklist.dicentang_oleh harus NULL';
    ASSERT (SELECT selesai FROM checklist_aksi WHERE lokasi_id = l), 'checklist tetap ada dan selesai';

    -- hapus kegiatan: penilaian kegiatan itu ikut terhapus (CASCADE; bukan SET NULL, supaya tidak berubah
    -- menjadi penilaian umum dan bentrok dengan ux_penilaian_risiko), penilaian umum lokasi tetap ada
    INSERT INTO penilaian_risiko(lokasi_id,kegiatan_id,waktu,metode,nilai_c,level_dasar,level_efektif)
        VALUES (l, NULL, '2030-05-01 09:00', 'heat_index', 33, 2, 3);
    ASSERT st_delete_kegiatan(k) = 1, 'hapus kegiatan';
    ASSERT (SELECT count(*) FROM penilaian_risiko WHERE lokasi_id = l) = 1, 'hanya penilaian umum yang tersisa';
    ASSERT (SELECT kegiatan_id FROM penilaian_risiko WHERE lokasi_id = l) IS NULL, 'penilaian umum tetap ada';

    -- hapus lokasi: semua anak hilang
    k := st_insert_kegiatan(l, 'K cascade 2', '2030-05-02 09:00', '2030-05-02 10:00', 'ringan', false);
    ASSERT st_delete_lokasi(l) = 1, 'hapus lokasi';
    SELECT (SELECT count(*) FROM kelompok_rentan WHERE lokasi_id = l) + (SELECT count(*) FROM kegiatan WHERE lokasi_id = l)
         + (SELECT count(*) FROM pembacaan_cuaca WHERE lokasi_id = l) + (SELECT count(*) FROM penilaian_risiko WHERE lokasi_id = l)
         + (SELECT count(*) FROM checklist_aksi WHERE lokasi_id = l) + (SELECT count(*) FROM insiden WHERE lokasi_id = l) INTO n;
    ASSERT n = 0, format('CASCADE: masih ada %s baris anak', n);

    -- hapus aksi: checklist yang merujuknya ikut terhapus
    l := st_insert_lokasi('Lokasi Aksi', 'puskesmas', NULL, 0, 0);
    INSERT INTO aksi_rekomendasi (jenis_lokasi, level, urutan, teks, sumber)
        VALUES ('puskesmas', 1, 999, 'Aksi uji sementara', 'uji') RETURNING id INTO a;
    PERFORM st_centang_aksi(l, DATE '2030-05-01', a, true, NULL);
    DELETE FROM aksi_rekomendasi WHERE id = a;
    ASSERT (SELECT count(*) FROM checklist_aksi WHERE lokasi_id = l) = 0, 'hapus aksi harus menghapus checklistnya';
    RAISE NOTICE 'uji 5 (CASCADE/SET NULL): lulus';
END
$$;

-- -----------------------------------------------------------------------------
-- 6. Fungsi CRUD: nilai kembalian, "tidak ditemukan" = 0
-- -----------------------------------------------------------------------------
DO $$
DECLARE u integer; l integer; k integer; i integer; r record; n integer;
BEGIN
    -- pengguna
    u := st_insert_pengguna('uji_crud', 'hash-1', 'Nama Crud', 'admin', true);
    ASSERT (SELECT username FROM st_select_pengguna(u)) = 'uji_crud', 'select pengguna by id';
    ASSERT (SELECT count(*) FROM st_select_pengguna()) >= 3, 'select pengguna semua';
    SELECT * INTO r FROM st_select_pengguna_by_username('uji_crud');
    ASSERT r.password_hash = 'hash-1' AND r.peran = 'admin' AND r.aktif, 'by_username menyertakan hash';
    ASSERT NOT EXISTS (SELECT 1 FROM st_select_pengguna_by_username('tidak_ada')), 'username tak dikenal -> 0 baris';
    -- st_select_pengguna_lengkap: semua pengguna beserta hash, urut id, satu kueri
    ASSERT (SELECT count(*) FROM st_select_pengguna_lengkap()) = (SELECT count(*) FROM pengguna), 'lengkap: semua pengguna';
    ASSERT (SELECT password_hash FROM st_select_pengguna_lengkap() WHERE id = u) = 'hash-1', 'lengkap menyertakan hash';
    ASSERT (SELECT array_agg(id ORDER BY id) FROM st_select_pengguna_lengkap()) = (SELECT array_agg(id ORDER BY id) FROM pengguna), 'lengkap: urutan id';
    ASSERT st_update_pengguna(u, 'uji_crud2', 'Nama Baru', 'petugas', false) = 1, 'update pengguna';
    SELECT * INTO r FROM st_select_pengguna(u);
    ASSERT r.username = 'uji_crud2' AND r.nama = 'Nama Baru' AND r.peran = 'petugas' AND NOT r.aktif, 'nilai setelah update pengguna';
    ASSERT st_update_password(u, 'hash-2') = 1, 'update password';
    ASSERT (SELECT password_hash FROM st_select_pengguna_by_username('uji_crud2')) = 'hash-2', 'hash berubah';
    ASSERT st_update_pengguna(999999999, 'x', 'x', 'admin', true) = 0, 'update pengguna tak ada = 0';
    ASSERT st_update_password(999999999, 'x') = 0, 'update password tak ada = 0';
    ASSERT st_delete_pengguna(999999999) = 0, 'hapus pengguna tak ada = 0';
    ASSERT st_delete_pengguna(u) = 1, 'hapus pengguna';
    ASSERT st_delete_pengguna(u) = 0, 'hapus pengguna dua kali = 0';

    -- lokasi
    l := st_insert_lokasi('Lokasi Crud', 'tempat_kerja', 'Alamat', -7.7, 110.3);
    SELECT * INTO r FROM st_select_lokasi(l);
    ASSERT r.nama = 'Lokasi Crud' AND r.jenis = 'tempat_kerja' AND r.lat = -7.7 AND r.dibuat_oleh IS NULL, 'select lokasi';
    ASSERT st_update_lokasi(l, 'Lokasi Crud 2', 'olahraga', NULL, 1.5, 2.5) = 1, 'update lokasi';
    SELECT * INTO r FROM st_select_lokasi(l);
    ASSERT r.nama = 'Lokasi Crud 2' AND r.jenis = 'olahraga' AND r.alamat IS NULL AND r.lon = 2.5, 'nilai setelah update lokasi';
    ASSERT st_update_lokasi(999999999, 'x', 'sekolah', NULL, 0, 0) = 0, 'update lokasi tak ada = 0';
    ASSERT (SELECT count(*) FROM st_select_lokasi()) >= 4, 'select lokasi semua';
    PERFORM pg_temp.harap_galat($q$SELECT st_update_lokasi(1, 'x', 'sekolah', NULL, 95, 0)$q$, '23514', 'update lokasi lat buruk lewat fungsi');
    PERFORM pg_temp.harap_galat($q$SELECT st_insert_lokasi('x', 'salah', NULL, 0, 0)$q$, '23514', 'insert lokasi jenis buruk lewat fungsi');

    -- kegiatan
    k := st_insert_kegiatan(l, 'Fun Run Uji', '2030-06-01 15:00', '2030-06-01 17:00', 'berat', true, 'lari', 'belum_terlatih', 150);
    SELECT * INTO r FROM st_select_kegiatan(p_id => k);
    ASSERT r.jenis_olahraga = 'lari' AND r.profil_peserta = 'belum_terlatih' AND r.jumlah_peserta = 150
       AND r.status = 'terjadwal' AND r.lokasi_nama = 'Lokasi Crud 2', 'select kegiatan';
    ASSERT st_update_kegiatan(k, l, 'Fun Run Uji 2', '2030-06-01 06:00', '2030-06-01 07:30', 'sedang', true,
                              'lari', 'terlatih', 160, 'terjadwal') = 1, 'update kegiatan';
    ASSERT (SELECT nama FROM st_select_kegiatan(p_id => k)) = 'Fun Run Uji 2', 'nilai setelah update kegiatan';
    ASSERT st_ubah_status_kegiatan(k, 'dipindah') = 1, 'ubah status';
    ASSERT (SELECT status FROM st_select_kegiatan(p_id => k)) = 'dipindah', 'status berubah';
    ASSERT st_ubah_status_kegiatan(999999999, 'selesai') = 0, 'ubah status tak ada = 0';
    ASSERT st_update_kegiatan(999999999, l, 'x', '2030-06-01 06:00', '2030-06-01 07:30', 'sedang', true, NULL, NULL, 0, 'terjadwal') = 0,
           'update kegiatan tak ada = 0';
    PERFORM pg_temp.harap_galat(format($q$SELECT st_update_kegiatan(%s,%s,'x','2030-06-01 06:00','2030-06-01 07:30','sedang',true,'lari',NULL,0,'terjadwal')$q$, k, l),
                                '23514', 'update kegiatan olahraga setengah-NULL lewat fungsi');
    -- filter rentang: beririsan dengan [dari, sampai)
    ASSERT (SELECT count(*) FROM st_select_kegiatan(l, '2030-06-01 07:00', '2030-06-01 09:00')) = 1, 'rentang beririsan di ujung akhir';
    ASSERT (SELECT count(*) FROM st_select_kegiatan(l, '2030-06-01 07:30', '2030-06-01 09:00')) = 0, 'selesai = dari tidak beririsan';
    ASSERT (SELECT count(*) FROM st_select_kegiatan(l, '2030-06-01 04:00', '2030-06-01 06:00')) = 0, 'sampai = mulai tidak beririsan';
    ASSERT (SELECT count(*) FROM st_select_kegiatan(l)) = 1, 'filter lokasi saja';
    ASSERT (SELECT count(*) FROM st_select_kegiatan(NULL, '2030-06-01 00:00', '2030-06-02 00:00')) = 1, 'filter rentang tanpa lokasi';
    ASSERT st_delete_kegiatan(k) = 1 AND st_delete_kegiatan(k) = 0, 'hapus kegiatan 1 lalu 0';

    -- insiden
    i := st_insert_insiden(l, '2030-06-02 10:00', 'heat_stroke', 1, 'Dilarikan ke RS', NULL);
    SELECT * INTO r FROM st_select_insiden(p_id => i);
    ASSERT r.kategori = 'heat_stroke' AND r.tindakan = 'Dilarikan ke RS' AND r.dicatat_oleh IS NULL AND r.dicatat_oleh_nama IS NULL, 'select insiden';
    ASSERT st_update_insiden(i, '2030-06-02 11:00', 'kelelahan_panas', 3, 'Diberi minum') = 1, 'update insiden';
    SELECT * INTO r FROM st_select_insiden(p_id => i);
    ASSERT r.kategori = 'kelelahan_panas' AND r.jumlah_orang = 3 AND r.waktu = '2030-06-02 11:00', 'nilai setelah update insiden';
    ASSERT st_update_insiden(999999999, '2030-06-02 11:00', 'pingsan', 1, NULL) = 0, 'update insiden tak ada = 0';
    PERFORM pg_temp.harap_galat(format($q$SELECT st_update_insiden(%s,'2030-06-02 11:00','pingsan',0,NULL)$q$, i), '23514', 'update insiden jumlah 0');
    PERFORM st_insert_insiden(l, '2030-06-03 10:00', 'pingsan', 1);
    ASSERT (SELECT count(*) FROM st_select_insiden(l)) = 2, 'select insiden per lokasi';
    ASSERT (SELECT count(*) FROM st_select_insiden(l, '2030-06-03 00:00', '2030-06-04 00:00')) = 1, 'rentang insiden';
    ASSERT (SELECT count(*) FROM st_select_insiden(l, '2030-06-03 10:00', '2030-06-03 10:00')) = 0, 'sampai eksklusif';
    ASSERT (SELECT id FROM st_select_insiden(l) LIMIT 1) <> i, 'urut terbaru dulu';
    ASSERT st_delete_insiden(i) = 1 AND st_delete_insiden(i) = 0, 'hapus insiden 1 lalu 0';

    ASSERT st_delete_lokasi(l) = 1 AND st_delete_lokasi(l) = 0, 'hapus lokasi 1 lalu 0';
    ASSERT NOT EXISTS (SELECT 1 FROM st_select_lokasi(l)), 'lokasi terhapus tidak terbaca';
    RAISE NOTICE 'uji 6 (CRUD): lulus';
END
$$;

-- -----------------------------------------------------------------------------
-- 7. Kelompok rentan: ganti himpunan secara atomik
-- -----------------------------------------------------------------------------
DO $$
DECLARE l integer := pg_temp.id('lokasi'); n integer;
BEGIN
    DELETE FROM kelompok_rentan WHERE lokasi_id = l;
    ASSERT st_simpan_kelompok_rentan(l, ARRAY['anak','lansia'], ARRAY[20, 4]) = 2, 'simpan 2 kelompok';
    ASSERT (SELECT jumlah FROM st_select_kelompok_rentan(l) WHERE kategori = 'anak') = 20, 'jumlah anak';
    ASSERT st_simpan_kelompok_rentan(l, ARRAY['ibu_hamil'], ARRAY[0]) = 1, 'ganti dengan 1 kelompok (jumlah 0 boleh)';
    ASSERT (SELECT count(*) FROM st_select_kelompok_rentan(l)) = 1, 'himpunan lama terganti';
    ASSERT (SELECT kategori FROM st_select_kelompok_rentan(l)) = 'ibu_hamil', 'kategori baru';

    -- galat di tengah: himpunan lama harus utuh (atomik)
    PERFORM pg_temp.harap_galat(format($q$SELECT st_simpan_kelompok_rentan(%s, ARRAY['anak','anak'], ARRAY[1,2])$q$, l), '23505', 'kategori ganda dalam array');
    ASSERT (SELECT count(*) FROM st_select_kelompok_rentan(l)) = 1 AND (SELECT kategori FROM st_select_kelompok_rentan(l)) = 'ibu_hamil',
           'setelah galat, himpunan lama harus utuh';
    PERFORM pg_temp.harap_galat(format($q$SELECT st_simpan_kelompok_rentan(%s, ARRAY['balita'], ARRAY[1])$q$, l), '23514', 'kategori buruk');
    PERFORM pg_temp.harap_galat(format($q$SELECT st_simpan_kelompok_rentan(%s, ARRAY['anak'], ARRAY[-1])$q$, l), '23514', 'jumlah negatif');
    PERFORM pg_temp.harap_galat(format($q$SELECT st_simpan_kelompok_rentan(%s, ARRAY['anak','lansia'], ARRAY[1])$q$, l), '22023', 'panjang array beda');
    PERFORM pg_temp.harap_galat($q$SELECT st_simpan_kelompok_rentan(999999999, ARRAY['anak'], ARRAY[1])$q$, '23503', 'lokasi tak ada');
    ASSERT st_simpan_kelompok_rentan(l, ARRAY[]::text[], ARRAY[]::integer[]) = 0, 'array kosong menghapus semua';
    ASSERT (SELECT count(*) FROM st_select_kelompok_rentan(l)) = 0, 'kosong';
    RAISE NOTICE 'uji 7 (kelompok rentan): lulus';
END
$$;

-- -----------------------------------------------------------------------------
-- 8. Upsert cuaca
-- -----------------------------------------------------------------------------
DO $$
DECLARE l integer := pg_temp.id('lokasi'); n integer; v_lama timestamp; v_baru timestamp; r record;
BEGIN
    ASSERT st_upsert_pembacaan_cuaca(l,
        ARRAY['2031-01-01 10:00','2031-01-01 11:00','2031-01-01 12:00']::timestamp[],
        ARRAY[30.0, 31.0, 32.0], ARRAY[70.0, 65.0, 60.0], ARRAY[33.0, 34.0, 35.0], ARRAY[5.0, 6.0, 7.0]) = 3, 'upsert awal 3 baris';
    UPDATE pembacaan_cuaca SET diambil_pada = timestamp '2000-01-01 00:00' WHERE lokasi_id = l AND waktu >= '2031-01-01';
    -- ulang: 2 jam sama (nilai baru) + 1 jam baru; hasil harus 4 baris, bukan 6
    ASSERT st_upsert_pembacaan_cuaca(l,
        ARRAY['2031-01-01 11:00','2031-01-01 12:00','2031-01-01 13:00']::timestamp[],
        ARRAY[41.0, 42.0, 43.0], ARRAY[50.0, 45.0, 40.0], NULL, NULL) = 3, 'upsert kedua: 3 baris terdampak';
    SELECT count(*) INTO n FROM pembacaan_cuaca WHERE lokasi_id = l AND waktu >= '2031-01-01';
    ASSERT n = 4, format('upsert tidak boleh menggandakan: %s baris', n);
    SELECT * INTO r FROM st_select_pembacaan_cuaca(l, '2031-01-01 11:00', '2031-01-01 12:00');
    ASSERT r.suhu_c = 41.0 AND r.kelembapan = 50.0 AND r.suhu_semu_c IS NULL AND r.indeks_uv IS NULL, 'nilai diperbarui (semu/uv jadi NULL)';
    ASSERT r.diambil_pada > timestamp '2000-01-01', 'diambil_pada diperbarui';
    ASSERT (SELECT suhu_c FROM st_select_pembacaan_cuaca(l, '2031-01-01 10:00', '2031-01-01 11:00')) = 30.0, 'jam 10 tidak tersentuh';
    ASSERT (SELECT diambil_pada FROM st_select_pembacaan_cuaca(l, '2031-01-01 10:00', '2031-01-01 11:00')) = timestamp '2000-01-01', 'diambil_pada jam 10 tetap';
    ASSERT (SELECT count(*) FROM st_select_pembacaan_cuaca(l, '2031-01-01 10:00', '2031-01-01 13:00')) = 3, 'rentang [dari, sampai) eksklusif';
    ASSERT (SELECT array_agg(waktu ORDER BY waktu) FROM st_select_pembacaan_cuaca(l, '2031-01-01 00:00')) =
           ARRAY['2031-01-01 10:00','2031-01-01 11:00','2031-01-01 12:00','2031-01-01 13:00']::timestamp[], 'urut waktu naik';

    -- waktu ganda dalam satu panggilan: yang terakhir menang, tanpa galat
    ASSERT st_upsert_pembacaan_cuaca(l, ARRAY['2031-02-01 10:00','2031-02-01 10:00']::timestamp[],
                                     ARRAY[20.0, 25.0], ARRAY[50.0, 55.0]) = 1, 'waktu ganda dalam batch -> 1 baris';
    ASSERT (SELECT suhu_c FROM st_select_pembacaan_cuaca(l, '2031-02-01 10:00', '2031-02-01 11:00')) = 25.0, 'yang terakhir menang';
    ASSERT st_upsert_pembacaan_cuaca(l, ARRAY[]::timestamp[], ARRAY[]::double precision[], ARRAY[]::double precision[]) = 0, 'batch kosong';

    PERFORM pg_temp.harap_galat(format($q$SELECT st_upsert_pembacaan_cuaca(%s, ARRAY['2031-03-01 10:00']::timestamp[], ARRAY[30.0,31.0], ARRAY[50.0])$q$, l), '22023', 'panjang array beda');
    PERFORM pg_temp.harap_galat(format($q$SELECT st_upsert_pembacaan_cuaca(%s, ARRAY['2031-03-01 10:00']::timestamp[], ARRAY[30.0], ARRAY[101.0])$q$, l), '23514', 'kelembapan 101 lewat fungsi');
    ASSERT (SELECT count(*) FROM st_select_pembacaan_cuaca(l, '2031-03-01 00:00', '2031-03-02 00:00')) = 0, 'galat tidak meninggalkan baris';
    PERFORM pg_temp.harap_galat($q$SELECT st_upsert_pembacaan_cuaca(999999999, ARRAY['2031-03-01 10:00']::timestamp[], ARRAY[30.0], ARRAY[50.0])$q$, '23503', 'lokasi tak ada');
    RAISE NOTICE 'uji 8 (upsert cuaca): lulus';
END
$$;

-- -----------------------------------------------------------------------------
-- 9. Penilaian: simpan massal idempoten + select
-- -----------------------------------------------------------------------------
DO $$
DECLARE l integer := pg_temp.id('lokasi'); k integer := pg_temp.id('kegiatan'); n integer;
BEGIN
    ASSERT st_simpan_penilaian(l, NULL, ARRAY['2032-01-01 10:00','2032-01-01 11:00']::timestamp[], ARRAY['heat_index','heat_index'],
                               ARRAY[35.0, 38.0], ARRAY[2, 2]::smallint[], ARRAY[3, 3]::smallint[]) = 2, 'simpan awal';
    ASSERT st_simpan_penilaian(l, NULL, ARRAY['2032-01-01 11:00','2032-01-01 12:00']::timestamp[], ARRAY['heat_index','heat_index'],
                               ARRAY[39.0, 41.0], ARRAY[2, 3]::smallint[], ARRAY[3, 4]::smallint[]) = 2, 'simpan ulang';
    SELECT count(*) INTO n FROM st_select_penilaian(l, '2032-01-01 00:00', '2032-01-02 00:00');
    ASSERT n = 3, format('penilaian tidak boleh ganda: %s baris', n);
    ASSERT (SELECT nilai_c FROM st_select_penilaian(l, '2032-01-01 11:00', '2032-01-01 12:00')) = 39.0, 'nilai jam 11 diganti';
    -- penilaian kegiatan terpisah dari penilaian umum pada waktu yang sama
    ASSERT st_simpan_penilaian(l, k, ARRAY['2032-01-01 11:00']::timestamp[], ARRAY['wbgt'], ARRAY[31.0], ARRAY[2]::smallint[], ARRAY[2]::smallint[]) = 1,
           'penilaian kegiatan';
    ASSERT (SELECT count(*) FROM st_select_penilaian(l, '2032-01-01 00:00', '2032-01-02 00:00')) = 3, 'umum tidak terpengaruh';
    ASSERT (SELECT count(*) FROM st_select_penilaian(l, '2032-01-01 00:00', '2032-01-02 00:00', k)) = 1, 'penilaian per kegiatan';
    PERFORM pg_temp.harap_galat(format($q$SELECT st_simpan_penilaian(%s, NULL, ARRAY['2032-02-01 10:00']::timestamp[], ARRAY['wbgt'], ARRAY[1.0], ARRAY[1]::smallint[], ARRAY[0]::smallint[])$q$, l),
                                '23514', 'efektif < dasar lewat fungsi');
    PERFORM pg_temp.harap_galat(format($q$SELECT st_simpan_penilaian(%s, NULL, ARRAY['2032-02-01 10:00']::timestamp[], ARRAY['wbgt'], ARRAY[1.0,2.0], ARRAY[1]::smallint[], ARRAY[1]::smallint[])$q$, l),
                                '22023', 'panjang array beda');
    -- ux_penilaian_risiko: duplikat langsung ditolak, termasuk dua penilaian umum (kegiatan_id NULL)
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO penilaian_risiko(lokasi_id,kegiatan_id,waktu,metode,nilai_c,level_dasar,level_efektif) VALUES (%s,NULL,'2032-01-01 10:00','heat_index',1,0,0)$q$, l),
                                '23505', 'penilaian umum ganda');
    PERFORM pg_temp.harap_galat(format($q$INSERT INTO penilaian_risiko(lokasi_id,kegiatan_id,waktu,metode,nilai_c,level_dasar,level_efektif) VALUES (%s,%s,'2032-01-01 11:00','wbgt',1,0,0)$q$, l, k),
                                '23505', 'penilaian kegiatan ganda');
    -- metode berbeda pada waktu yang sama boleh
    INSERT INTO penilaian_risiko(lokasi_id,kegiatan_id,waktu,metode,nilai_c,level_dasar,level_efektif) VALUES (l, NULL, '2032-01-01 10:00', 'wbgt', 1, 0, 0);
    -- ganda di dalam satu batch: yang TERAKHIR menang, hasil 1 baris
    ASSERT st_simpan_penilaian(l, NULL, ARRAY['2032-03-01 10:00','2032-03-01 10:00','2032-03-01 09:00']::timestamp[], ARRAY['heat_index','heat_index','heat_index'],
                               ARRAY[30.0, 31.0, 20.0], ARRAY[1, 1, 0]::smallint[], ARRAY[1, 2, 0]::smallint[]) = 2, 'batch dengan duplikat -> 2 baris';
    ASSERT (SELECT nilai_c FROM st_select_penilaian(l, '2032-03-01 10:00', '2032-03-01 11:00')) = 31.0, 'duplikat dalam batch: yang terakhir menang (nilai)';
    ASSERT (SELECT level_efektif FROM st_select_penilaian(l, '2032-03-01 10:00', '2032-03-01 11:00')) = 2, 'duplikat dalam batch: yang terakhir menang (level)';
    -- ulang: ON CONFLICT memperbarui, jumlah baris tetap
    ASSERT st_simpan_penilaian(l, NULL, ARRAY['2032-03-01 10:00']::timestamp[], ARRAY['heat_index'], ARRAY[44.0], ARRAY[3]::smallint[], ARRAY[3]::smallint[]) = 1, 'upsert ulang';
    ASSERT (SELECT count(*) FROM st_select_penilaian(l, '2032-03-01 00:00', '2032-03-02 00:00')) = 2, 'upsert ulang tidak menggandakan';
    ASSERT (SELECT nilai_c FROM st_select_penilaian(l, '2032-03-01 10:00', '2032-03-01 11:00')) = 44.0, 'upsert ulang memperbarui nilai';
    -- penilaian kegiatan pada (waktu, metode) yang sama dengan penilaian umum tidak menimpanya
    ASSERT st_simpan_penilaian(l, k, ARRAY['2032-03-01 10:00']::timestamp[], ARRAY['heat_index'], ARRAY[10.0], ARRAY[0]::smallint[], ARRAY[0]::smallint[]) = 1, 'penilaian kegiatan 2';
    ASSERT (SELECT nilai_c FROM st_select_penilaian(l, '2032-03-01 10:00', '2032-03-01 11:00')) = 44.0, 'penilaian umum tidak tertimpa';
    RAISE NOTICE 'uji 9 (penilaian): lulus';
END
$$;

-- -----------------------------------------------------------------------------
-- 10. Checklist harian
-- -----------------------------------------------------------------------------
DO $$
DECLARE l integer := pg_temp.id('lokasi'); u integer := pg_temp.id('pengguna');
        a1 integer; a2 integer; a_lain integer; n integer; r record; v_wkt timestamp;
BEGIN
    -- lokasi uji bertipe sekolah
    SELECT min(id) INTO a1 FROM aksi_rekomendasi WHERE jenis_lokasi = 'sekolah' AND level = 3;
    SELECT max(id) INTO a2 FROM aksi_rekomendasi WHERE jenis_lokasi = 'sekolah' AND level = 3;
    SELECT min(id) INTO a_lain FROM aksi_rekomendasi WHERE jenis_lokasi = 'olahraga' AND level = 3;
    SELECT count(*) INTO n FROM aksi_rekomendasi WHERE jenis_lokasi = 'sekolah' AND level = 3;

    ASSERT (SELECT count(*) FROM st_select_checklist_harian(l, DATE '2033-01-01', 3::smallint)) = n, 'daftar aksi level 3 untuk sekolah';
    ASSERT (SELECT count(*) FROM st_select_checklist_harian(l, DATE '2033-01-01', 3::smallint) WHERE selesai) = 0, 'awalnya belum ada yang dicentang';
    ASSERT (SELECT count(*) FROM st_select_checklist_harian(999999999, DATE '2033-01-01', 3::smallint)) = 0, 'lokasi tak ada -> kosong';
    ASSERT (SELECT array_agg(urutan ORDER BY urutan) FROM st_select_checklist_harian(l, DATE '2033-01-01', 3::smallint))
         = (SELECT array_agg(urutan ORDER BY urutan) FROM aksi_rekomendasi WHERE jenis_lokasi = 'sekolah' AND level = 3), 'urutan sesuai';

    ASSERT st_centang_aksi(l, DATE '2033-01-01', a1, true, u) = 1, 'centang';
    SELECT * INTO r FROM st_select_checklist_harian(l, DATE '2033-01-01', 3::smallint) WHERE aksi_id = a1;
    ASSERT r.selesai AND r.dicentang_oleh = 'Pengguna Uji' AND r.waktu_centang IS NOT NULL, 'status centang + nama pengguna';
    v_wkt := r.waktu_centang;
    ASSERT abs(extract(epoch FROM (fn_sekarang_wib() - v_wkt))) < 60, 'waktu_centang = waktu WIB sekarang';
    -- hari lain tidak terpengaruh
    ASSERT (SELECT count(*) FROM st_select_checklist_harian(l, DATE '2033-01-02', 3::smallint) WHERE selesai) = 0, 'tanggal lain bersih';

    -- upsert: centang ulang oleh petugas lain memperbarui baris yang sama
    PERFORM pg_sleep(0.01);
    ASSERT st_centang_aksi(l, DATE '2033-01-01', a1, true, (SELECT id FROM pengguna WHERE username = 'petugas')) = 1, 'centang ulang';
    ASSERT (SELECT count(*) FROM checklist_aksi WHERE lokasi_id = l AND tanggal = DATE '2033-01-01' AND aksi_id = a1) = 1, 'upsert tidak menggandakan';
    SELECT * INTO r FROM st_select_checklist_harian(l, DATE '2033-01-01', 3::smallint) WHERE aksi_id = a1;
    ASSERT r.dicentang_oleh = 'Petugas Demo' AND r.waktu_centang > v_wkt, 'pencentang dan waktu diperbarui';

    -- batal centang
    ASSERT st_centang_aksi(l, DATE '2033-01-01', a1, false, u) = 1, 'batal centang';
    SELECT * INTO r FROM st_select_checklist_harian(l, DATE '2033-01-01', 3::smallint) WHERE aksi_id = a1;
    ASSERT NOT r.selesai AND r.dicentang_oleh IS NULL AND r.waktu_centang IS NULL, 'batal centang mengosongkan pencentang';
    -- centang pertama kali dengan selesai = false pun tersimpan sebagai baris
    ASSERT st_centang_aksi(l, DATE '2033-01-01', a2, false, u) = 1, 'baris false baru';
    ASSERT (SELECT count(*) FROM checklist_aksi WHERE lokasi_id = l AND tanggal = DATE '2033-01-01') = 2, 'dua baris checklist';

    PERFORM pg_temp.harap_galat(format($q$SELECT st_centang_aksi(%s, DATE '2033-01-01', %s, true, NULL)$q$, l, a_lain), '22023', 'aksi jenis lain');
    PERFORM pg_temp.harap_galat(format($q$SELECT st_centang_aksi(%s, DATE '2033-01-01', 999999999, true, NULL)$q$, l), '23503', 'aksi tak ada');
    PERFORM pg_temp.harap_galat($q$SELECT st_centang_aksi(999999999, DATE '2033-01-01', 1, true, NULL)$q$, '23503', 'lokasi tak ada');
    RAISE NOTICE 'uji 10 (checklist): lulus';
END
$$;

-- -----------------------------------------------------------------------------
-- 11. fn_ringkasan_bulanan pada data terkendali (Maret 2020)
-- -----------------------------------------------------------------------------
DO $$
DECLARE l integer; k integer; r record;
BEGIN
    l := st_insert_lokasi('Lokasi Ringkasan', 'sekolah', NULL, -7.8, 110.4);
    k := st_insert_kegiatan(l, 'K', '2020-03-05 09:00', '2020-03-05 10:00', 'sedang', true);
    -- hari 1: maks 0 | hari 2: maks 1 | hari 3: maks 4 | hari 4: maks 4  (heat_index umum)
    PERFORM st_simpan_penilaian(l, NULL,
        ARRAY['2020-03-01 06:00','2020-03-01 12:00','2020-03-02 06:00','2020-03-02 12:00',
              '2020-03-03 12:00','2020-03-03 13:00','2020-03-04 14:00']::timestamp[],
        ARRAY['heat_index','heat_index','heat_index','heat_index','heat_index','heat_index','heat_index'],
        ARRAY[25.0, 26.0, 27.0, 30.0, 52.0, 53.0, 55.0],
        ARRAY[0, 0, 0, 1, 4, 4, 4]::smallint[], ARRAY[0, 0, 0, 1, 4, 4, 4]::smallint[]);
    -- diabaikan: penilaian WBGT dan penilaian kegiatan pada hari 5 dan 6, serta bulan lain
    PERFORM st_simpan_penilaian(l, NULL, ARRAY['2020-03-05 12:00']::timestamp[], ARRAY['wbgt'], ARRAY[33.0], ARRAY[3]::smallint[], ARRAY[3]::smallint[]);
    PERFORM st_simpan_penilaian(l, k, ARRAY['2020-03-06 12:00']::timestamp[], ARRAY['heat_index'], ARRAY[45.0], ARRAY[3]::smallint[], ARRAY[3]::smallint[]);
    PERFORM st_simpan_penilaian(l, NULL, ARRAY['2020-02-29 12:00','2020-04-01 00:00']::timestamp[], ARRAY['heat_index','heat_index'],
                                ARRAY[45.0, 45.0], ARRAY[3, 3]::smallint[], ARRAY[3, 3]::smallint[]);
    -- insiden: 2 di Maret (3 + 2 orang, termasuk 31 Maret 23:59), 1 di April (00:00 tepat), 1 di Februari
    PERFORM st_insert_insiden(l, '2020-03-01 10:00', 'pingsan', 3);
    PERFORM st_insert_insiden(l, '2020-03-31 23:59', 'dehidrasi', 2);
    PERFORM st_insert_insiden(l, '2020-04-01 00:00', 'pingsan', 9);
    PERFORM st_insert_insiden(l, '2020-02-29 23:59', 'pingsan', 9);
    -- kegiatan di Maret: 1 dipindah, 2 dibatalkan, 1 selesai, 1 terjadwal; satu dibatalkan di April
    PERFORM st_insert_kegiatan(l, 'a', '2020-03-10 09:00', '2020-03-10 10:00', 'sedang', true, NULL, NULL, 0, 'dipindah');
    PERFORM st_insert_kegiatan(l, 'b', '2020-03-11 09:00', '2020-03-11 10:00', 'sedang', true, NULL, NULL, 0, 'dibatalkan');
    PERFORM st_insert_kegiatan(l, 'c', '2020-03-31 23:00', '2020-04-01 01:00', 'sedang', true, NULL, NULL, 0, 'dibatalkan');
    PERFORM st_insert_kegiatan(l, 'd', '2020-03-12 09:00', '2020-03-12 10:00', 'sedang', true, NULL, NULL, 0, 'selesai');
    PERFORM st_insert_kegiatan(l, 'e', '2020-04-01 09:00', '2020-04-01 10:00', 'sedang', true, NULL, NULL, 0, 'dibatalkan');

    SELECT * INTO r FROM fn_ringkasan_bulanan(l, 2020, 3);
    ASSERT r.hari_aman = 1,            format('hari_aman=%s', r.hari_aman);
    ASSERT r.hari_waspada = 1,         format('hari_waspada=%s', r.hari_waspada);
    ASSERT r.hari_sangat_waspada = 0,  format('hari_sangat_waspada=%s', r.hari_sangat_waspada);
    ASSERT r.hari_bahaya = 0,          format('hari_bahaya=%s', r.hari_bahaya);
    ASSERT r.hari_ekstrem = 2,         format('hari_ekstrem=%s', r.hari_ekstrem);
    ASSERT r.hari_tanpa_data = 27,     format('hari_tanpa_data=%s', r.hari_tanpa_data);
    ASSERT r.jumlah_insiden = 2,       format('jumlah_insiden=%s', r.jumlah_insiden);
    ASSERT r.orang_terdampak = 5,      format('orang_terdampak=%s', r.orang_terdampak);
    ASSERT r.kegiatan_dipindah = 1,    format('kegiatan_dipindah=%s', r.kegiatan_dipindah);
    ASSERT r.kegiatan_dibatalkan = 2,  format('kegiatan_dibatalkan=%s', r.kegiatan_dibatalkan);

    -- bulan tanpa data: tepat satu baris, semua nol, seluruh hari tanpa data
    SELECT * INTO r FROM fn_ringkasan_bulanan(l, 2019, 2);
    ASSERT r.hari_aman + r.hari_waspada + r.hari_sangat_waspada + r.hari_bahaya + r.hari_ekstrem = 0 AND r.hari_tanpa_data = 28
       AND r.jumlah_insiden = 0 AND r.orang_terdampak = 0, 'bulan kosong (Feb 2019 = 28 hari)';
    ASSERT (SELECT count(*) FROM fn_ringkasan_bulanan(l, 2019, 2)) = 1, 'selalu satu baris';
    -- level Sangat Waspada dan Bahaya terpisah
    PERFORM st_simpan_penilaian(l, NULL, ARRAY['2020-05-01 12:00','2020-05-02 12:00']::timestamp[], ARRAY['heat_index','heat_index'],
                                ARRAY[35.0, 42.0], ARRAY[2, 3]::smallint[], ARRAY[2, 3]::smallint[]);
    SELECT * INTO r FROM fn_ringkasan_bulanan(l, 2020, 5);
    ASSERT r.hari_sangat_waspada = 1 AND r.hari_bahaya = 1, 'level 2 dan 3 terhitung terpisah';
    -- lokasi lain tidak ikut dihitung; NULL = gabungan semua lokasi
    ASSERT (SELECT hari_sangat_waspada + hari_bahaya FROM fn_ringkasan_bulanan(NULL, 2020, 5)) = 2, 'NULL = semua lokasi (hanya data uji di Mei 2020)';
    PERFORM pg_temp.harap_galat('SELECT * FROM fn_ringkasan_bulanan(1, 2020, 13)', '22023', 'bulan 13');
    PERFORM pg_temp.harap_galat('SELECT * FROM fn_ringkasan_bulanan(1, 2020, 0)', '22023', 'bulan 0');

    -- data seed: jumlah hari per level + tanpa data = jumlah hari bulan ini
    SELECT * INTO r FROM fn_ringkasan_bulanan(
        (SELECT id FROM lokasi WHERE jenis = 'sekolah' AND nama LIKE 'SD Negeri%'),
        extract(year FROM fn_hari_ini_wib())::integer, extract(month FROM fn_hari_ini_wib())::integer);
    ASSERT r.hari_aman + r.hari_waspada + r.hari_sangat_waspada + r.hari_bahaya + r.hari_ekstrem + r.hari_tanpa_data
         = (date_trunc('month', fn_hari_ini_wib()) + interval '1 month')::date - date_trunc('month', fn_hari_ini_wib())::date,
           'seed: total hari bulan ini';
    ASSERT r.hari_ekstrem + r.hari_bahaya >= 1, 'seed: ada hari Bahaya/Ekstrem bulan ini (hari panas)';
    RAISE NOTICE 'uji 11 (ringkasan bulanan): lulus';
END
$$;

-- -----------------------------------------------------------------------------
-- 12. fn_jam_berbahaya
-- -----------------------------------------------------------------------------
DO $$
DECLARE l integer; n integer; sd integer; besok date := fn_hari_ini_wib() + 1;
BEGIN
    l := st_insert_lokasi('Lokasi Jam', 'olahraga', NULL, -7.8, 110.4);
    PERFORM st_simpan_penilaian(l, NULL,
        ARRAY['2034-01-01 05:00','2034-01-01 08:00','2034-01-01 10:00','2034-01-01 12:00','2034-01-01 14:00','2034-01-02 14:00']::timestamp[],
        ARRAY['heat_index','heat_index','heat_index','heat_index','heat_index','heat_index'],
        ARRAY[25.0, 30.0, 36.0, 42.0, 53.0, 53.0],
        ARRAY[0, 1, 2, 3, 4, 4]::smallint[], ARRAY[0, 1, 2, 3, 4, 4]::smallint[]);
    ASSERT (SELECT count(*) FROM fn_jam_berbahaya(l, DATE '2034-01-01')) = 3, 'default level_min=2 -> jam 10, 12, 14';
    ASSERT (SELECT array_agg(jam ORDER BY jam) FROM fn_jam_berbahaya(l, DATE '2034-01-01')) = ARRAY[10, 12, 14], 'jam berbahaya';
    ASSERT (SELECT count(*) FROM fn_jam_berbahaya(l, DATE '2034-01-01', 3::smallint)) = 2, 'level_min=3';
    ASSERT (SELECT count(*) FROM fn_jam_berbahaya(l, DATE '2034-01-01', 4::smallint)) = 1, 'level_min=4';
    ASSERT (SELECT count(*) FROM fn_jam_berbahaya(l, DATE '2034-01-01', 0::smallint)) = 5, 'level_min=0 -> semua jam bernilai';
    ASSERT (SELECT count(*) FROM fn_jam_berbahaya(l, DATE '2034-01-03')) = 0, 'tanggal tanpa data';
    ASSERT (SELECT level_efektif FROM fn_jam_berbahaya(l, DATE '2034-01-01') WHERE jam = 12) = 3, 'level jam 12';
    ASSERT (SELECT count(*) FROM fn_jam_berbahaya(l, DATE '2034-01-02', 4::smallint)) = 1, 'hanya tanggal yang diminta (batas tengah malam)';

    -- data seed: besok di SD, siang berbahaya, pagi aman
    SELECT id INTO sd FROM lokasi WHERE nama LIKE 'SD Negeri%';
    ASSERT (SELECT count(*) FROM fn_jam_berbahaya(sd, besok) WHERE jam = 14 AND level_efektif = 4) = 1, 'seed: pukul 14 level 4';
    ASSERT (SELECT count(*) FROM fn_jam_berbahaya(sd, besok) WHERE jam IN (5, 6)) = 0, 'seed: pukul 05-06 tidak berbahaya';
    ASSERT (SELECT count(*) FROM fn_jam_berbahaya(sd, besok) WHERE jam BETWEEN 10 AND 16) = 7, 'seed: 10-16 semuanya berbahaya';
    RAISE NOTICE 'uji 12 (jam berbahaya): lulus';
END
$$;

-- -----------------------------------------------------------------------------
-- 13. Trigger diperbarui_pada
-- -----------------------------------------------------------------------------
DO $$
DECLARE l integer := pg_temp.id('lokasi'); k integer := pg_temp.id('kegiatan'); a timestamp; b timestamp; dibuat timestamp;
BEGIN
    SELECT diperbarui_pada, dibuat_pada INTO a, dibuat FROM lokasi WHERE id = l;
    PERFORM pg_sleep(0.02);
    PERFORM st_update_lokasi(l, 'Lokasi Uji Diubah', 'sekolah', 'Jl. Baru', -7.78, 110.37);
    SELECT diperbarui_pada INTO b FROM lokasi WHERE id = l;
    ASSERT b > a, 'lokasi.diperbarui_pada harus bertambah';
    ASSERT (SELECT dibuat_pada FROM lokasi WHERE id = l) = dibuat, 'dibuat_pada tidak berubah';
    -- tidak bisa dipaksa mundur lewat UPDATE
    UPDATE lokasi SET diperbarui_pada = timestamp '2000-01-01' WHERE id = l;
    ASSERT (SELECT diperbarui_pada FROM lokasi WHERE id = l) > b, 'trigger menimpa nilai manual';

    SELECT diperbarui_pada INTO a FROM kegiatan WHERE id = k;
    PERFORM pg_sleep(0.02);
    PERFORM st_ubah_status_kegiatan(k, 'selesai');
    SELECT diperbarui_pada INTO b FROM kegiatan WHERE id = k;
    ASSERT b > a, 'kegiatan.diperbarui_pada harus bertambah';
    -- zona waktu: nilai default dalam WIB, bukan UTC/zona sesi
    ASSERT abs(extract(epoch FROM (fn_sekarang_wib() - (now() AT TIME ZONE 'Asia/Jakarta')))) < 5, 'fn_sekarang_wib = WIB';
    RAISE NOTICE 'uji 13 (trigger): lulus';
END
$$;

-- -----------------------------------------------------------------------------
-- 14. Fungsi referensi dan login
-- -----------------------------------------------------------------------------
DO $$
DECLARE r record;
BEGIN
    ASSERT (SELECT count(*) FROM st_select_ambang_risiko()) = 5, 'ambang_risiko 5 baris';
    ASSERT (SELECT array_agg(level ORDER BY level) FROM st_select_ambang_risiko()) = ARRAY[0, 1, 2, 3, 4]::smallint[], 'level 0..4 berurutan';
    ASSERT (SELECT nama FROM st_select_ambang_risiko() WHERE level = 2) = 'Sangat Waspada', 'nama level 2';
    ASSERT (SELECT count(*) FROM st_select_ambang_wbgt()) = 10, 'ambang_wbgt terisi';
    ASSERT (SELECT count(*) FROM st_select_aksi_rekomendasi()) >= 48, 'aksi_rekomendasi terisi';
    ASSERT (SELECT count(*) FROM st_select_aksi_rekomendasi('sekolah', 3::smallint)) >= 2, 'filter aksi per jenis dan level';
    ASSERT (SELECT count(*) FROM st_select_aksi_rekomendasi(p_level => 1::smallint)) >= 12, 'filter aksi per level';
    ASSERT (SELECT count(*) FROM st_select_aksi_rekomendasi() WHERE sumber IS NULL OR sumber = '') = 0, 'setiap aksi punya sumber';
    ASSERT (SELECT count(*) FROM st_select_kota_referensi()) = 12, 'kota_referensi 12';

    SELECT * INTO r FROM st_select_pengguna_by_username('admin');
    ASSERT r.peran = 'admin' AND r.aktif AND r.password_hash LIKE 'pbkdf2-sha256$100000$%', 'login admin demo';
    SELECT * INTO r FROM st_select_pengguna_by_username('petugas');
    ASSERT r.peran = 'petugas' AND r.password_hash LIKE 'pbkdf2-sha256$100000$%', 'login petugas demo';
    ASSERT (SELECT count(*) FROM st_select_pengguna() WHERE username = 'admin') = 1, 'select pengguna tanpa hash';
    RAISE NOTICE 'uji 14 (referensi + login): lulus';
END
$$;

ROLLBACK;

DO $$
BEGIN
    RAISE NOTICE 'uji_db: SEMUA LULUS';
END
$$;
