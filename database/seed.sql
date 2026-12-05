-- =============================================================================
-- SiagaPanas: data awal + data demo. Jalankan setelah setup.sql dan functions.sql.
-- Idempoten: mengosongkan semua tabel (RESTART IDENTITY) lalu mengisi ulang.
--
-- Semua tanggal relatif terhadap hari ini WIB (fn_hari_ini_wib()), sehingga demo
-- selalu punya "besok" dan prakiraan 7 hari ke depan.
--
-- RUMUS DATA CUACA CONTOH ("hari panas", per jam, hari ke-d = -1..+6 dari hari ini)
--   f(h) = bentuk harian 0..1 (0 = terdingin pukul 05.00, 1 = terpanas pukul 14.00):
--          05<=h<=14 : 0.5*(1 - cos(pi*(h-5)/9))
--          h>14      : 0.5*(1 + cos(pi*(h-14)/15))        (turun sampai 05.00 esok hari)
--          h<5       : 0.5*(1 + cos(pi*(h+10)/15))        (lanjutan malam sebelumnya)
--   suhu_c     = Tmin + (Tmax(d) - Tmin) * f(h) + offset_lokasi
--                Tmin = 25.0 C ; Tmax(d) untuk d=-1..6 = 35.5, 36, 36, 35, 33.5, 36, 32, 34.5 C
--                offset_lokasi: sekolah 0.0, puskesmas 0.3, lapangan olahraga 0.6
--   kelembapan = RHmax - (RHmax - RHmin(d)) * f(h) ; RHmax = 88 %, RHmin(d) = 45 + 3*(36 - Tmax(d)) %
--   suhu_semu_c = suhu + 0.33*e - 0.7*1.5 - 4.0  (pendekatan apparent temperature BoM, angin 1,5 m/s;
--                 e = RH/100 * 6.105 * exp(17.27*T/(237.7+T)) hPa)
--   indeks_uv  = 11 * sin(pi*(h-6)/12)^1.5 untuk 06<=h<=18, selain itu 0
--   radiasi_langsung (DNI) = 700 * sin(pi*(h-6)/12) W/m2 untuk 06<h<18, selain itu 0 (sama dengan DataContohCuaca)
--   Hasil: pagi (05-06) Aman/Waspada, tengah hari Bahaya (heat index ~ 40-46 C), hari lebih sejuk
--   (d=+4, +6) hanya Sangat Waspada. Ini DATA CONTOH, bukan prakiraan sungguhan.
-- penilaian_risiko contoh dihitung dari data itu dengan heat index NOAA (Rothfusz) di SQL, kegiatan_id
-- NULL, metode heat_index. Level efektif = min(4, dasar + 1) jika dasar >= 1 dan lokasi punya kelompok
-- rentan (jumlah > 0), sesuai docs/kontrak-domain.md.
-- =============================================================================
\set ON_ERROR_STOP on
SET client_encoding = 'UTF8';

TRUNCATE checklist_aksi, insiden, penilaian_risiko, pembacaan_cuaca, kegiatan, kelompok_rentan,
         lokasi, pengguna, aksi_rekomendasi, ambang_wbgt, ambang_risiko, kota_referensi
         RESTART IDENTITY CASCADE;

-- -----------------------------------------------------------------------------
-- 1. ambang_risiko (kategori NOAA, derajat Celsius; docs/kontrak-domain.md "Aturan risiko")
-- -----------------------------------------------------------------------------
INSERT INTO ambang_risiko (level, nama, hi_min_c, hi_max_c, warna_hex) VALUES
    (0, 'Aman',           NULL, 26.7, '#2E7D32'),
    (1, 'Waspada',        26.7, 32.2, '#F9A825'),
    (2, 'Sangat Waspada', 32.2, 39.4, '#EF6C00'),
    (3, 'Bahaya',         39.4, 51.7, '#C62828'),
    (4, 'Bahaya Ekstrem', 51.7, NULL, '#6A1B9A');

-- -----------------------------------------------------------------------------
-- 2. Akun demo (password dipublikasikan di docs/kontrak-domain.md; bukan password pribadi)
--    Hash dibuat oleh database/alat/buat_hash.py (PBKDF2-HMAC-SHA256, 100.000 iterasi).
--    Periksa dengan: python3 database/alat/buat_hash.py --cek
-- -----------------------------------------------------------------------------
INSERT INTO pengguna (username, password_hash, nama, peran) VALUES
    ('admin',   'pbkdf2-sha256$100000$rsdsev+HyWoFKL7nOMsdwQ==$cFggwsZFfy0MkKp2BIwiKiOhKUiK/L1DLTqsZ20Fi/4=', 'Administrator Demo', 'admin'),
    ('petugas', 'pbkdf2-sha256$100000$TFxJRI/kTlaXHjI0t8d05Q==$HTa888ziOIIMRtKV0KXg90Xy+5IHiKor3aM6VT2gs08=', 'Petugas Demo',       'petugas');

-- -----------------------------------------------------------------------------
-- 3. Lokasi demo (area Yogyakarta). Koordinat perkiraan di kawasan tersebut, cukup untuk grid cuaca
--    Open-Meteo (~1-10 km); BUKAN hasil geocoding resmi per bangunan.
-- -----------------------------------------------------------------------------
INSERT INTO lokasi (nama, jenis, alamat, lat, lon, dibuat_oleh) VALUES
    ('SD Negeri Kotabaru (contoh)',      'sekolah',    'Kotabaru, Gondokusuman, Kota Yogyakarta',     -7.7845, 110.3725, (SELECT id FROM pengguna WHERE username = 'admin')),
    ('Puskesmas Gondokusuman (contoh)',  'puskesmas',  'Gondokusuman, Kota Yogyakarta',               -7.7870, 110.3880, (SELECT id FROM pengguna WHERE username = 'admin')),
    ('Stadion Mandala Krida',            'olahraga',   'Jl. Kenari, Muja Muju, Umbulharjo, Kota Yogyakarta', -7.7920, 110.3865, (SELECT id FROM pengguna WHERE username = 'admin'));

INSERT INTO kelompok_rentan (lokasi_id, kategori, jumlah)
SELECT l.id, v.kategori, v.jumlah
FROM (VALUES
    ('SD Negeri Kotabaru (contoh)',     'anak',      240),
    ('Puskesmas Gondokusuman (contoh)', 'lansia',     35),
    ('Puskesmas Gondokusuman (contoh)', 'ibu_hamil',  12)
) AS v(nama, kategori, jumlah)
JOIN lokasi l ON l.nama = v.nama;

-- -----------------------------------------------------------------------------
-- 4. Kegiatan demo (relatif terhadap hari ini WIB)
-- -----------------------------------------------------------------------------
INSERT INTO kegiatan (lokasi_id, nama, mulai, selesai, intensitas, luar_ruang,
                      jenis_olahraga, profil_peserta, jumlah_peserta, status)
SELECT l.id, v.nama, fn_hari_ini_wib() + v.hari + v.t_mulai, fn_hari_ini_wib() + v.hari + v.t_selesai,
       v.intensitas, v.luar_ruang, v.jenis_olahraga, v.profil_peserta, v.jumlah, v.status
FROM (VALUES
    -- besok: tiga kegiatan inti demo
    ('SD Negeri Kotabaru (contoh)',     'Upacara Bendera',                   1, time '10:00', time '12:00', 'sedang', true,  NULL,   NULL,            240, 'terjadwal'),
    ('Stadion Mandala Krida',           'Fun Run 5K Yogyakarta',             1, time '15:00', time '17:00', 'berat',  true,  'lari', 'belum_terlatih', 150, 'terjadwal'),
    ('Puskesmas Gondokusuman (contoh)', 'Senam Lansia di Aula',             1, time '08:00', time '09:00', 'ringan', false, NULL,   NULL,             30, 'terjadwal'),
    -- masa lalu: bahan Laporan bulanan
    ('SD Negeri Kotabaru (contoh)',     'Lomba Olahraga Antar Kelas (dipindah ke aula)', -2, time '09:00', time '11:00', 'berat', true, NULL, NULL, 240, 'dipindah'),
    ('Stadion Mandala Krida',           'Latihan Sepak Bola Klub',          -1, time '14:00', time '16:00', 'berat',  true,  'sepak_bola', 'terlatih', 22, 'dibatalkan')
) AS v(lokasi, nama, hari, t_mulai, t_selesai, intensitas, luar_ruang, jenis_olahraga, profil_peserta, jumlah, status)
JOIN lokasi l ON l.nama = v.lokasi;

-- -----------------------------------------------------------------------------
-- 5. Referensi riset: ambang_wbgt, aksi_rekomendasi, kota_referensi
-- -----------------------------------------------------------------------------
-- Sumber: docs/riset/wbgt-acsm-2023.md ("Seed ambang_wbgt"): ACSM Expert Consensus Statement on Exertional Heat
-- Illness (Roberts dkk., Curr Sports Med Rep 22(4):134-149, 2023), Tabel 7, Kategori wilayah 3 (iklim lembap).
-- terlatih = kolom "teraklimatisasi, bugar, risiko rendah"; belum_terlatih = "belum teraklimatisasi, tidak bugar,
-- risiko tinggi". Batas disimpan SEBAGAIMANA TERCETAK, resolusi 0,1 C, min dan max sama-sama inklusif;
-- baris pertama min = 0, baris terakhir max = NULL. Aturan cari: bulatkan WBGT ke 1 desimal
-- (MidpointRounding.AwayFromZero), lalu min <= v <= max. Pemetaan band ke level 0..4 = keputusan desain.
-- Peringatan: corrigendum Tabel 7 belum diperiksa (lihat file riset).
INSERT INTO ambang_wbgt (profil_peserta, level, wbgt_min_c, wbgt_max_c, aksi_singkat) VALUES
    ('belum_terlatih', 0,  0.0, 18.3, 'Normal'),
    ('belum_terlatih', 1, 18.4, 25.6, 'Tambah istirahat, pantau cairan, kurangi durasi total'),
    ('belum_terlatih', 2, 25.7, 27.8, 'Tambah istirahat, kurangi intensitas dan durasi'),
    ('belum_terlatih', 3, 27.9, 30.0, 'Istirahat:kerja 1:1, batasi latihan intens'),
    ('belum_terlatih', 4, 30.1, NULL, 'Batalkan atau hentikan latihan/kompetisi'),
    ('terlatih',       0,  0.0, 25.6, 'Normal; pantau cairan, batasi perlengkapan pelindung'),
    ('terlatih',       1, 25.7, 27.8, 'Normal; tambah istirahat (min. 3x/jam @4 menit)'),
    ('terlatih',       2, 27.9, 30.0, 'Tambah istirahat (min. 4x @4 menit), durasi <2 jam'),
    ('terlatih',       3, 30.1, 32.2, 'Maks. 1 jam, tanpa latihan kondisi, istirahat 20 menit'),
    ('terlatih',       4, 32.3, NULL, 'Batalkan');

-- Sumber: docs/riset/aksi-rekomendasi.md (butir diparafrase dari sumber primer; kolom sumber memuat rujukan yang
-- diperluas dari kode di file riset). Penetapan butir ke level 1-4 adalah penilaian penyusun, bukan klasifikasi
-- resmi sumbernya. Level 0 (Aman) sengaja tanpa aksi. Catatan: file riset menyebut 48 baris, tabelnya memuat 51.
INSERT INTO aksi_rekomendasi (jenis_lokasi, level, urutan, teks, sumber) VALUES
    ('sekolah', 1, 1, 'Sediakan air minum dan ingatkan siswa minum teratur, tanpa menunggu haus.',
     'Kemenkes RI, Tips Menghadapi Cuaca Panas Tak Biasa (2023); WHO, Heat and health (fact sheet)'),
    ('sekolah', 1, 2, 'Jadwalkan kegiatan luar ruang di pagi atau sore; hindari paparan langsung sekitar pukul 11.00-15.00.',
     'Kemenkes RI, Tips Menghadapi Cuaca Panas Tak Biasa (2023); CDC, HeatRisk Levels'),
    ('sekolah', 1, 3, 'Anjurkan siswa memakai topi dan pakaian ringan yang longgar.',
     'Kemenkes RI, Tips Menghadapi Cuaca Panas Tak Biasa (2023)'),
    ('sekolah', 2, 1, 'Perpendek olahraga dan upacara luar ruang; tambah jeda istirahat di tempat teduh.',
     'CDC, Youth Acclimatization (6-13 tahun)'),
    ('sekolah', 2, 2, 'Beri kesempatan minum minimal tiap 15-30 menit selama kegiatan, walau siswa belum haus.',
     'CDC, Youth Acclimatization (6-13 tahun)'),
    ('sekolah', 2, 3, 'Pantau siswa yang rentan (anak kecil, penyakit kronis) dan periksa kondisinya berkala.',
     'WHO, Heat and health (fact sheet); CDC, Five Steps on hot days'),
    ('sekolah', 3, 1, 'Pindahkan atau tunda kegiatan luar ruang ke hari atau jam yang lebih sejuk.',
     'CDC, HeatRisk Levels'),
    ('sekolah', 3, 2, 'Tetap jalankan kegiatan hanya di ruang teduh dan berventilasi, dengan istirahat lebih sering.',
     'CDC, Youth Acclimatization (6-13 tahun)'),
    ('sekolah', 3, 3, 'Siapkan prosedur menanggapi gejala sakit akibat panas (pusing, lemas, mual) dan tunjuk petugas.',
     'CDC/NIOSH, Heat Stress Workplace Recommendations'),
    ('sekolah', 4, 1, 'Batalkan kegiatan fisik di luar ruang; ubah ke kegiatan dalam ruang.',
     'CDC, Youth Acclimatization (6-13 tahun); ACSM Expert Consensus Statement 2023'),
    ('sekolah', 4, 2, 'Pastikan semua siswa berada di ruang sejuk dengan air minum tersedia.',
     'WHO, Heat and health (fact sheet)'),
    ('sekolah', 4, 3, 'Segera tangani siswa bergejala heat stroke sebagai kegawatdaruratan dan hubungi layanan kesehatan.',
     'ACSM Expert Consensus Statement 2023; CDC, Five Steps on hot days'),
    ('puskesmas', 1, 1, 'Ingatkan pasien dan pengunjung untuk minum cukup dan berteduh.',
     'Kemenkes RI, Tips Menghadapi Cuaca Panas Tak Biasa (2023)'),
    ('puskesmas', 1, 2, 'Identifikasi pasien lansia, penyakit kronis, dan ibu hamil yang berisiko lebih tinggi.',
     'CDC, Five Steps on hot days; WHO, Heat and health (fact sheet)'),
    ('puskesmas', 1, 3, 'Pastikan ruang tunggu teduh dan berventilasi.',
     'WHO, Heat and health (fact sheet)'),
    ('puskesmas', 2, 1, 'Sediakan ruang tunggu yang sejuk; beberapa jam di tempat sejuk menurunkan risiko panas.',
     'WHO, Heat and health (fact sheet); CDC, Five Steps on hot days'),
    ('puskesmas', 2, 2, 'Edukasi pasien membedakan gejala heat exhaustion dan heat stroke.',
     'CDC, Five Steps on hot days; Kemenkes RI, Tips Menghadapi Cuaca Panas Tak Biasa (2023)'),
    ('puskesmas', 2, 3, 'Tinjau obat pasien (misalnya diuretik, obat tekanan darah) yang menambah risiko panas.',
     'CDC, Heat and Medications'),
    ('puskesmas', 2, 4, 'Pakai kipas hanya jika suhu ruang di bawah sekitar 32 °C (90 °F); di atas itu kipas dapat menaikkan suhu tubuh.',
     'CDC, Five Steps on hot days'),
    ('puskesmas', 3, 1, 'Antisipasi kenaikan kunjungan dan kasus akibat panas; siapkan staf dan perlengkapan.',
     'CDC, HeatRisk Levels'),
    ('puskesmas', 3, 2, 'Prioritaskan dan hubungi berkala pasien rentan yang tinggal sendiri.',
     'WHO, Heat and health (fact sheet)'),
    ('puskesmas', 3, 3, 'Siapkan protokol pendinginan dan penanganan darurat gejala heat stroke.',
     'CDC, Five Steps on hot days'),
    ('puskesmas', 4, 1, 'Siapkan layanan untuk lonjakan kunjungan yang sangat mungkin terjadi.',
     'CDC, HeatRisk Levels'),
    ('puskesmas', 4, 2, 'Rujuk segera pasien dengan gejala heat stroke ke fasilitas gawat darurat.',
     'CDC, Five Steps on hot days; ACSM Expert Consensus Statement 2023'),
    ('puskesmas', 4, 3, 'Periksa kondisi lansia dan warga rentan di wilayah kerja secara aktif.',
     'WHO, Heat and health (fact sheet)'),
    ('tempat_kerja', 1, 1, 'Sediakan air minum yang sejuk; pekerja minum teratur tanpa menunggu haus.',
     'OSHA, Heat: Water. Rest. Shade'),
    ('tempat_kerja', 1, 2, 'Izinkan istirahat dan minum bila pekerja merasa tidak nyaman karena panas.',
     'CDC/NIOSH, Heat Stress Workplace Recommendations'),
    ('tempat_kerja', 1, 3, 'Jadwalkan pekerjaan berat di jam yang lebih sejuk (pagi atau sore).',
     'NWS, Heat Forecast Tools'),
    ('tempat_kerja', 2, 1, 'Wajibkan jeda istirahat; semakin tinggi tekanan panas, semakin sering dan panjang jedanya.',
     'OSHA, Heat: Water. Rest. Shade'),
    ('tempat_kerja', 2, 2, 'Sediakan area teduh atau sejuk untuk istirahat.',
     'OSHA, Heat: Water. Rest. Shade'),
    ('tempat_kerja', 2, 3, 'Aklimatisasi pekerja baru: naikkan waktu di panas bertahap selama 7-14 hari.',
     'CDC/NIOSH, Heat Stress Workplace Recommendations'),
    ('tempat_kerja', 2, 4, 'Bandingkan ISBB (WBGT) lokasi dengan NAB iklim kerja Permenaker 5/2018 (mis. 31,0 °C beban ringan pada siklus kerja 75-100%).',
     'Permenaker No. 5 Tahun 2018'),
    ('tempat_kerja', 3, 1, 'Batasi pekerjaan fisik berat dan gunakan pekerja pengganti bila perlu.',
     'NWS, Heat Forecast Tools'),
    ('tempat_kerja', 3, 2, 'Terapkan jadwal kerja-istirahat yang ketat; jangan lewati jeda.',
     'OSHA, Heat: Water. Rest. Shade'),
    ('tempat_kerja', 3, 3, 'Beri minuman elektrolit untuk pekerjaan lebih dari dua jam.',
     'OSHA, Heat: Water. Rest. Shade'),
    ('tempat_kerja', 3, 4, 'Terapkan sistem rekan (buddy) dan prosedur tanggap gejala sakit akibat panas.',
     'CDC/NIOSH, Heat Stress Workplace Recommendations'),
    ('tempat_kerja', 4, 1, 'Hentikan atau tunda pekerjaan fisik berat di luar ruang; geser ke jam yang lebih sejuk.',
     'NWS, Heat Forecast Tools'),
    ('tempat_kerja', 4, 2, 'Pindahkan istirahat ke ruang sejuk atau ber-AC yang jauh dari sumber panas.',
     'OSHA, Heat: Water. Rest. Shade'),
    ('tempat_kerja', 4, 3, 'Pekerja saling mengawasi; hubungi bantuan darurat bila muncul gejala heat stroke.',
     'CDC/NIOSH, Heat Stress Workplace Recommendations'),
    ('olahraga', 1, 1, 'Minum teratur sebelum, saat, dan sesudah latihan.',
     'Kemenkes RI, Tips Menghadapi Cuaca Panas Tak Biasa (2023); CDC, Youth Acclimatization (6-13 tahun)'),
    ('olahraga', 1, 2, 'Pakai pakaian ringan, longgar, berwarna terang, dan topi.',
     'Kemenkes RI, Tips Menghadapi Cuaca Panas Tak Biasa (2023)'),
    ('olahraga', 1, 3, 'Aktivitas normal; pantau asupan cairan dan batasi perlengkapan pelindung.',
     'ACSM Expert Consensus Statement 2023'),
    ('olahraga', 2, 1, 'Tambah jeda istirahat; peserta teraklimatisasi minimal 3 jeda per jam masing-masing 4 menit.',
     'ACSM Expert Consensus Statement 2023'),
    ('olahraga', 2, 2, 'Peserta belum terlatih: perbesar rasio istirahat:kerja, kurangi intensitas dan durasi total.',
     'ACSM Expert Consensus Statement 2023'),
    ('olahraga', 2, 3, 'Minum tiap 15-30 menit selama aktivitas.',
     'CDC, Youth Acclimatization (6-13 tahun)'),
    ('olahraga', 3, 1, 'Peserta belum terlatih: rasio istirahat:kerja 1:1 dan batasi latihan intens.',
     'ACSM Expert Consensus Statement 2023'),
    ('olahraga', 3, 2, 'Peserta terlatih: batasi total aktivitas (kurang dari 2 jam; maks 1 jam pada WBGT 30,1-32,2 °C), tanpa latihan kondisi.',
     'ACSM Expert Consensus Statement 2023'),
    ('olahraga', 3, 3, 'Awasi ketat peserta berisiko; hentikan bila tampak gejala awal.',
     'ACSM Expert Consensus Statement 2023'),
    ('olahraga', 4, 1, 'Batalkan atau hentikan latihan dan pertandingan luar ruang.',
     'ACSM Expert Consensus Statement 2023'),
    ('olahraga', 4, 2, 'Alihkan ke dalam ruang atau hari dan jam yang lebih sejuk.',
     'CDC, HeatRisk Levels'),
    ('olahraga', 4, 3, 'Perlakukan heat stroke sebagai kegawatdaruratan: dinginkan dan segera panggil bantuan medis.',
     'ACSM Expert Consensus Statement 2023');

-- Sumber: docs/riset/kota-referensi.md. Koordinat = titik pusat kota dari geocoding Open-Meteo (5 Des 2026);
-- 6 kota dari daftar suhu tertinggi BMKG (via media, belum diverifikasi di situs BMKG), 6 lain untuk sebaran wilayah.
INSERT INTO kota_referensi (nama, provinsi, lat, lon) VALUES
    ('Medan', 'Sumatera Utara', 3.58333, 98.66667),
    ('Pekanbaru', 'Riau', 0.51667, 101.44167),
    ('Jakarta', 'DKI Jakarta', -6.21462, 106.84513),
    ('Semarang', 'Jawa Tengah', -6.99306, 110.42083),
    ('Surabaya', 'Jawa Timur', -7.24917, 112.75083),
    ('Pontianak', 'Kalimantan Barat', -0.03194, 109.325),
    ('Banjarmasin', 'Kalimantan Selatan', -3.31987, 114.59075),
    ('Palu', 'Sulawesi Tengah', -0.90833, 119.87083),
    ('Makassar', 'Sulawesi Selatan', -5.14861, 119.43194),
    ('Kupang', 'Nusa Tenggara Timur', -10.17083, 123.60694),
    ('Ambon', 'Maluku', -3.69583, 128.18333),
    ('Jayapura', 'Papua', -2.53371, 140.71812);

-- -----------------------------------------------------------------------------
-- 6. Data cuaca contoh "hari panas": hari ini -1 .. +6, per jam, 3 lokasi (576 baris)
-- -----------------------------------------------------------------------------
INSERT INTO pembacaan_cuaca (lokasi_id, waktu, suhu_c, kelembapan, suhu_semu_c, indeks_uv, radiasi_langsung)
SELECT s.lokasi_id, s.waktu, s.suhu, s.rh,
       round((s.suhu + 0.33 * (s.rh / 100.0 * 6.105 * exp(17.27 * s.suhu / (237.7 + s.suhu))) - 0.7 * 1.5 - 4.0)::numeric, 1)::double precision,
       s.uv, s.dni
FROM (
    SELECT b.lokasi_id, b.waktu,
           round((25.0 + b.off + (b.tmax - 25.0) * b.f)::numeric, 1)::double precision AS suhu,
           round((88.0 - (88.0 - (45.0 + 3.0 * (36.0 - b.tmax))) * b.f)::numeric, 0)::double precision AS rh,
           round((CASE WHEN b.h BETWEEN 6 AND 18 THEN 11.0 * power(sin(pi() * (b.h - 6) / 12.0), 1.5) ELSE 0 END)::numeric, 1)::double precision AS uv,
           round((CASE WHEN b.h > 6 AND b.h < 18 THEN 700.0 * sin(pi() * (b.h - 6) / 12.0) ELSE 0 END)::numeric, 0)::double precision AS dni
    FROM (
        SELECT l.id AS lokasi_id,
               (fn_hari_ini_wib() + d.d) + h.h * interval '1 hour' AS waktu,
               h.h,
               (ARRAY[35.5, 36.0, 36.0, 35.0, 33.5, 36.0, 32.0, 34.5])[d.d + 2] AS tmax,
               CASE l.jenis WHEN 'sekolah' THEN 0.0 WHEN 'puskesmas' THEN 0.3 ELSE 0.6 END AS off,
               CASE WHEN h.h BETWEEN 5 AND 14 THEN 0.5 * (1 - cos(pi() * (h.h - 5) / 9.0))
                    WHEN h.h > 14             THEN 0.5 * (1 + cos(pi() * (h.h - 14) / 15.0))
                    ELSE                           0.5 * (1 + cos(pi() * (h.h + 10) / 15.0)) END AS f
        FROM lokasi l
        CROSS JOIN generate_series(-1, 6) AS d(d)
        CROSS JOIN generate_series(0, 23) AS h(h)
    ) b
) s;

-- -----------------------------------------------------------------------------
-- 7. penilaian_risiko contoh (heat index NOAA dihitung di SQL; hanya untuk data contoh,
--    implementasi resmi tetap SiagaPanas.Core.KalkulatorHeatIndex)
-- -----------------------------------------------------------------------------
CREATE FUNCTION pg_temp.hi_c(t_c double precision, rh double precision) RETURNS double precision
LANGUAGE plpgsql IMMUTABLE AS
$$
DECLARE
    t  double precision := t_c * 9.0 / 5.0 + 32.0;   -- derajat F
    hi double precision;
BEGIN
    hi := 0.5 * (t + 61.0 + (t - 68.0) * 1.2 + rh * 0.094);        -- rumus sederhana
    IF (hi + t) / 2.0 >= 80.0 THEN                                  -- regresi Rothfusz
        hi := -42.379 + 2.04901523 * t + 10.14333127 * rh - 0.22475541 * t * rh
              - 0.00683783 * t * t - 0.05481717 * rh * rh + 0.00122874 * t * t * rh
              + 0.00085282 * t * rh * rh - 0.00000199 * t * t * rh * rh;
        IF rh < 13 AND t BETWEEN 80 AND 112 THEN
            hi := hi - ((13.0 - rh) / 4.0) * sqrt((17.0 - abs(t - 95.0)) / 17.0);
        ELSIF rh > 85 AND t BETWEEN 80 AND 87 THEN
            hi := hi + ((rh - 85.0) / 10.0) * ((87.0 - t) / 5.0);
        END IF;
    END IF;
    RETURN (hi - 32.0) * 5.0 / 9.0;
END
$$;

INSERT INTO penilaian_risiko (lokasi_id, kegiatan_id, waktu, metode, nilai_c, level_dasar, level_efektif)
SELECT x.lokasi_id, NULL, x.waktu, 'heat_index', x.hi, lv.level,
       LEAST(4, lv.level + CASE WHEN lv.level >= 1 AND EXISTS (
                SELECT 1 FROM kelompok_rentan k WHERE k.lokasi_id = x.lokasi_id AND k.jumlah > 0)
            THEN 1 ELSE 0 END)::smallint
FROM (
    SELECT c.lokasi_id, c.waktu, round(pg_temp.hi_c(c.suhu_c, c.kelembapan)::numeric, 2)::double precision AS hi
    FROM pembacaan_cuaca c
) x
JOIN ambang_risiko lv ON (lv.hi_min_c IS NULL OR x.hi >= lv.hi_min_c) AND (lv.hi_max_c IS NULL OR x.hi < lv.hi_max_c);

-- -----------------------------------------------------------------------------
-- 8. Insiden dan checklist contoh (satu minggu terakhir)
-- -----------------------------------------------------------------------------
INSERT INTO insiden (lokasi_id, waktu, kategori, jumlah_orang, tindakan, dicatat_oleh)
SELECT l.id, fn_hari_ini_wib() + v.hari + v.jam, v.kategori, v.jumlah, v.tindakan, u.id
FROM (VALUES
    ('SD Negeri Kotabaru (contoh)',     -3, time '10:40', 'pingsan',    1, 'Siswa dipindahkan ke UKS, diberi minum, orang tua dihubungi.',              'petugas'),
    ('Puskesmas Gondokusuman (contoh)', -2, time '11:10', 'dehidrasi',  1, 'Pasien lansia di antrean luar diberi cairan oral dan dipindah ke ruang tunggu.', 'petugas'),
    ('Stadion Mandala Krida',           -1, time '08:40', 'kram_panas', 2, 'Pelari beristirahat di zona teduh dan minum larutan elektrolit.',           'admin')
) AS v(lokasi, hari, jam, kategori, jumlah, tindakan, pengguna)
JOIN lokasi l ON l.nama = v.lokasi
JOIN pengguna u ON u.username = v.pengguna;

-- Checklist hari kemarin untuk SD dan lapangan: aksi pada level efektif tertinggi hari itu;
-- aksi berurutan ganjil sudah dicentang, yang genap belum.
INSERT INTO checklist_aksi (lokasi_id, tanggal, aksi_id, selesai, dicentang_oleh, waktu_centang)
SELECT l.id, fn_hari_ini_wib() - 1, a.id, (a.urutan % 2 = 1),
       CASE WHEN a.urutan % 2 = 1 THEN u.id END,
       CASE WHEN a.urutan % 2 = 1 THEN (fn_hari_ini_wib() - 1) + time '07:30' + a.urutan * interval '10 minutes' END
FROM lokasi l
JOIN LATERAL (
    SELECT max(r.level_efektif) AS lv FROM penilaian_risiko r
    WHERE r.lokasi_id = l.id AND r.kegiatan_id IS NULL AND r.waktu >= fn_hari_ini_wib() - 1 AND r.waktu < fn_hari_ini_wib()
) m ON true
JOIN aksi_rekomendasi a ON a.jenis_lokasi = l.jenis AND a.level = m.lv
JOIN pengguna u ON u.username = CASE l.jenis WHEN 'sekolah' THEN 'petugas' ELSE 'admin' END
WHERE l.jenis IN ('sekolah', 'olahraga');
