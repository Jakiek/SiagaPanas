# SiagaPanas: Rancangan Teknis & Task List (Junior Project, proyek akhir)

> Versi 2.1, 5 Des 2026. Fokus hanya pada **proyek akhir**. Tugas praktikum di lab (worksheet tiap modul) tidak termasuk di sini.
> Tambahan v2.1: empat butir **Tugas Kelompok MVP Modul 10** (Web API sendiri, panduan penggunaan, skrip paket, uji black-box), mengikuti isi akhir repo SunSaver.
> Acuan skala adalah isi GitHub SunSaver, proyek akhir kelompok lama. Bagian bertanda **[placeholder: …]** belum bisa dipastikan, jadi jangan ditebak.

---

## 0. Ringkasan

**SiagaPanas** adalah aplikasi desktop Windows (C# WinForms, .NET 10, PostgreSQL) untuk admin sekolah, puskesmas, tempat kerja, **dan penyelenggara olahraga atau kegiatan outdoor** (pelatih klub, guru PJOK, panitia fun run, komunitas sepeda/hiking). Aplikasi ini **merencanakan dan mencatat respons terhadap panas ekstrem**:

- mengambil prakiraan suhu dan kelembapan dari Open-Meteo, lalu menghitung **heat index** untuk kegiatan umum dan **WBGT** untuk kegiatan olahraga;
- untuk kegiatan olahraga, ambang risiko dibedakan antara peserta terlatih dan belum terlatih (pendekatan konsensus ACSM 2023);
- menaikkan tingkat risiko bila di lokasi ada kelompok rentan;
- memperingatkan kegiatan luar ruang yang jatuh di jam berbahaya dan menyarankan jam yang aman;
- menyediakan checklist aksi, pencatatan insiden, dan laporan bulanan;
- menyediakan **Web API kecil** (read-only) agar perhitungan risiko panas bisa dipakai aplikasi lain.

Tema "Climate Action" dipenuhi lewat **adaptasi terhadap bahaya iklim** (SDG 13.1).

### Acuan skala: isi GitHub SunSaver (dicek ulang 5 Des 2026)

| Isi repo SunSaver | Padanan di SiagaPanas |
|---|---|
| Project WinForms .NET 10, ±7.500 baris C#, 7 halaman + 2 dialog | Skala yang sama: **7 halaman + 2 dialog**, tetapi dipisah ke project Core/Data/App (§3) |
| `SunSaver.Api`: ASP.NET Minimal API, 7 endpoint (kesehatan, tarif, kota, estimasi GET/POST, prakiraan, jelajah, geocode) | `SiagaPanas.Api`, 6 endpoint read-only (§7b) |
| `SunSaver.Tests`: 16 test (kalkulasi + API) | Unit test Core, test integrasi Data, test API (§9) |
| `PANDUAN_PENGGUNAAN.md`: instalasi, konfigurasi DB, cara pakai, Web API, build dari sumber | Sama (§8) |
| `paket/buat-paket.ps1` + `Jalankan-*.bat`: publish app + API single-file, salin SQL dan panduan, lalu zip | `paket/` dengan susunan serupa (§8) |
| Folder `Core/` (Open-Meteo, kalkulator, model), `Data/` (repositori), `Ui/` (tema, kontrol, halaman) | Struktur serupa |
| `supabase/migrations/*.sql` (227 baris: 4 tabel, CHECK, trigger, RLS) dan `supabase/tests/uji_rls.sql` | `database/setup.sql`, `functions.sql`, `seed.sql`, `tests/uji_db.sql` (PostgreSQL lokal saja, tanpa Supabase) |
| `README.md`: identitas, class diagram, tabel "fitur W1 → implementasi", daftar halaman, struktur, cara menjalankan, build `.exe`, koneksi PostgreSQL, **mekanisme demo** dengan rencana cadangan, catatan progres | README dengan susunan yang sama (§8) |
| `_config.yml` (GitHub Pages, tema minimal) | Sama |
| Tidak ada ERD, tabel uji black-box, maupun GitHub Release | ERD masuk README; tabel uji black-box (§8); Release v1.0 berisi zip paket |

Rubrik produk tetap berlaku untuk proyek akhir (`junpro/Modul 1/MODUL 1.pdf` hlm. 5):
- **Dokumentasi di GitHub 20%**: memakai Git, ada informasi akses demo, ada dokumentasi singkat penggunaan.
- **Demo tanpa error 20%**.
- **Desain PBO, orisinalitas, manfaat 20%**.

### Tugas Kelompok MVP Modul 10 (bagian dari proyek, bukan worksheet lab)

`junpro/Modul 10/MODUL 10 - FIX.pdf` hlm. 12 meminta, berdasarkan domain model yang sudah dikembangkan:
1. finalisasi aplikasi sampai berjalan dengan baik dan benar;
2. **"Tambahkan layanan web api untuk memperoleh nilai tambah"** → SiagaPanas memakai API Open-Meteo **dan** menyediakan `SiagaPanas.Api` sendiri (§7);
3. **panduan sederhana penggunaan aplikasi** → `PANDUAN_PENGGUNAAN.md` (§8);
4. **kemasan agar instalasi dan konfigurasi sederhana** → `paket/` + GitHub Release (§8);
5. **uji dengan framework Black Box Testing seperti Lab 10.2** → `docs/uji-blackbox.md` (§8).

Hasilnya dikumpulkan ke "Worksheet Homework Modul 10 – Minimum Viable Product". Keputusan pemilik (5 Des 2026): worksheet itu terlewat, jadi bukti MVP dikumpulkan lewat repo dan Release (lihat §11).

### ⚠️ Prasyarat: kamu memakai macOS

WinForms hanya bisa dijalankan di Windows. Pilihannya VM Windows 11 ARM di Mac (VMware Fusion, Parallels, atau UTM) atau PC Windows. Karena logika dipisah ke `SiagaPanas.Core` (target `net10.0`), kalkulasi, layanan cuaca, repositori, dan unit test tetap bisa dikerjakan dan dijalankan di Mac. Hanya UI yang butuh Windows.

Perangkat Windows: laptop teman, dipakai untuk menjalankan dan menguji UI.

---

## 1. Masalah, pengguna, pesaing (bahan bagian "Tentang" dan README)

**Masalah:**
- 2025 adalah tahun terpanas ke-6 di Indonesia ([Mongabay](https://mongabay.co.id/2026/07/31/bumi-makin-panas-waspada-bencana-dan-penyakit/)).
- BMKG mencatat suhu maksimum 37,6°C pada Oktober 2025, dengan suhu di atas 35°C tersebar luas ([Bisnis](https://kabar24.bisnis.com/read/20251015/15/1920645/ini-penyebab-suhu-panas-di-sebagian-wilayah-indonesia-dari-bmkg)).
- Kenaikan suhu berkaitan dengan meningkatnya kunjungan layanan kesehatan, sementara sistem peringatan dini belum merata ([UGM](https://ugm.ac.id/?p=95392)).
- BMKG masih mengembangkan indikator peringatan dini panas ekstrem.
- Institusi belum punya alat sederhana untuk **memutuskan** kegiatan luar ruang dan **mencatat** dampaknya.

**Pengguna:**
- **Admin** (TU sekolah, koordinator puskesmas, petugas K3): mengelola lokasi, pengguna, dan laporan.
- **Petugas** (guru piket, perawat, mandor): mengisi checklist, mencatat insiden, dan menjadwalkan kegiatan.
- **Penyelenggara olahraga/outdoor** (pelatih klub, guru PJOK, panitia lomba lari, koordinator komunitas): memakai peran Admin atau Petugas untuk lokasi jenis *Lapangan/Rute Olahraga*. Sasarannya **perencana di PC**, bukan atlet perorangan di HP. Versi mobile disebut sebagai pengembangan berikutnya.

**Pesaing:**

| Pesaing | Celah yang diisi SiagaPanas |
|---|---|
| Info BMKG | Cuaca, peringatan suhu ekstrem, dan imbauan umum; sistem peringatan dini panas masih dikembangkan bersama PMI (belum terverifikasi dari situs BMKG yang menolak akses otomatis). Tanpa keputusan kegiatan per profil peserta, jam aman, checklist, atau laporan |
| OSHA-NIOSH Heat Safety Tool | Heat index (bukan WBGT) per jam, level risiko, dan rekomendasi umum untuk pekerja perorangan di AS; tanpa profil peserta, keputusan kegiatan, checklist, insiden, atau laporan institusi |
| Aplikasi cuaca umum ("RealFeel") | Suhu terasa dan lokasi favorit tersimpan; tanpa keputusan kegiatan, checklist, insiden, atau laporan |
| Garmin Connect / Strava (cuaca saat latihan) | Menampilkan cuaca untuk atlet perorangan; Garmin menyesuaikan estimasi VO2 max dan Training Status saat suhu di atas 22 °C (aklimatisasi panas, hanya aktivitas GPS); Strava hanya menampilkan cuaca di halaman aktivitas (pelanggan). Keduanya tanpa WBGT/heat index bawaan dan tanpa keputusan *jalan/batasi/batalkan* untuk sebuah acara berdasarkan profil peserta (`docs/riset/pesaing-garmin-strava.md`, diakses 5 Des 2026) |

Sumber baris BMKG, OSHA-NIOSH, dan RealFeel: `docs/riset/pesaing-lain.md` (diakses 8 Des 2026).

---

## 2. Halaman & fitur (7 halaman + 2 dialog, setara SunSaver)

| # | Halaman / dialog | Isi | Kategori |
|---|---|---|---|
| D1 | **Dialog Masuk** | Login Admin/Petugas (password di-hash PBKDF2) | Wajib |
| D2 | **Dialog Pengaturan** | Connection string PostgreSQL + tombol *Uji koneksi*, mode offline, kelola pengguna (Admin) | Wajib |
| H1 | **Beranda / Dashboard** | Kartu **kondisi saat ini** per lokasi (suhu, kelembapan, heat index, level berwarna; disegarkan otomatis tiap 10 menit, seperti SunSaver), grafik heat index 7 hari, "jam berbahaya hari ini", kegiatan yang bentrok | Wajib |
| H2 | **Lokasi Saya** | CRUD lokasi dengan jenis *Sekolah / Puskesmas / Tempat Kerja / Lapangan-Rute Olahraga* (cari nama → koordinat lewat geocoding), dan kelompok rentan per lokasi | Wajib |
| H3 | **Jadwal Kegiatan** | CRUD kegiatan. Kegiatan olahraga punya **jenis olahraga** (lari, sepak bola/futsal, bersepeda, hiking, lainnya), **profil peserta** (terlatih / belum terlatih), dan durasi. Label bentrok dengan metode penilaian yang dipakai (heat index atau WBGT), tombol **Sarankan jam aman** | Wajib + fitur unggulan |
| H4 | **Aksi & Insiden** | Tab *Checklist Harian*: aksi sesuai level dan jenis lokasi, dicentang petugas. Tab *Insiden*: catat dan lihat insiden (pingsan, dehidrasi, dll.) | Nilai plus |
| H5 | **Jelajah Kota** | Peringkat risiko panas 7 hari di 12 kota Indonesia (tabel dan grafik). Klik dua kali untuk menambahkan kota sebagai lokasi. Padanan "Jelajah Data" SunSaver. | Nilai plus |
| H6 | **Laporan** | Ringkasan bulanan per lokasi (hari per level, insiden, kegiatan dipindah) dan **Ekspor PDF**. Tanpa opsi "semua lokasi" (keputusan 5 Des 2026: `IRepositoriLaporan` menerima satu `lokasiId`) | Wajib (ringkasan) + plus (PDF) |
| H7 | **Tentang** | Metodologi heat index, tabel ambang, referensi, disclaimer | Wajib (setara "Tentang" SunSaver) |

**Fitur pendukung yang berdampak:** mode offline (cache cuaca di DB dan data contoh), unit test kalkulator, installer/single-file `.exe`.

**Daftar 12 kota Jelajah Kota** disimpan sebagai tabel referensi `kota_referensi` (nama, provinsi, lat, lon), sama polanya dengan `tarif_listrik` SunSaver. Daftar dan alasannya: `docs/riset/kota-referensi.md` (koordinat dari geocoding Open-Meteo).

**Sengaja tidak dikerjakan:** peta satelit dan mesin grafik buatan sendiri (dua bagian terberat SunSaver; di sini grafik memakai library), Supabase/login cloud, tiga mode penyimpanan sekaligus, dark mode, multi bahasa, dan notifikasi WA/SMS.

---

## 3. Arsitektur & stack

```
SiagaPanas.slnx
├── src/SiagaPanas.Core      (net10.0)          Model/, Kalkulasi/, Cuaca/, Lokasi/ (geocoding), Layanan/, kontrak repositori
├── src/SiagaPanas.Data      (net10.0)          Postgres/: RepositoriBasis + repositori per tabel (Npgsql)
├── src/SiagaPanas.App       (net10.0-windows)  Ui/: Tema, Kontrol/, Dialog/, Halaman/; Program.cs; appsettings.example.json
├── src/SiagaPanas.Api       (net10.0)          ASP.NET Core Minimal API, read-only (§7b); SiagaPanas.Api.http untuk uji cepat
├── tests/SiagaPanas.Tests   (net10.0)          xUnit untuk Core, Data (integrasi), dan Api (bisa dijalankan di Mac)
├── database/                setup.sql, functions.sql, seed.sql, tests/uji_db.sql
├── paket/                   buat-paket.ps1 (Windows), buat-paket.sh (Mac), Jalankan-SiagaPanas.bat, Jalankan-API.bat
├── docs/                    rancangan/, uji-blackbox.md
├── README.md, PANDUAN_PENGGUNAAN.md, _config.yml (GitHub Pages)
```

Alur: **Halaman (UI) → Layanan (Core) → Repositori (Data) → PostgreSQL**. UI tidak pernah menulis SQL. `SiagaPanas.Api` memakai Layanan dan Repositori yang sama, sehingga logikanya tidak ditulis dua kali.

| Komponen | Pilihan | Alasan |
|---|---|---|
| Runtime | .NET 10 LTS | Sama dengan SunSaver; .NET 8 sudah habis dukungannya (10 Nov 2026) |
| UI | WinForms | Sama dengan SunSaver. Boleh memakai Designer atau kode, asal konsisten. |
| Database | PostgreSQL 17/18 lokal | Fokus mata kuliah basis data; tanpa ketergantungan cloud |
| Driver | Npgsql (SunSaver: 9.0.3; pakai versi terbaru yang mendukung .NET 10) | Query selalu terparameter |
| HTTP/JSON | `HttpClient` + `System.Text.Json` | Bawaan .NET |
| Grafik | ScottPlot.WinForms | Menghindari GDI+ buatan sendiri seperti SunSaver |
| PDF | QuestPDF, Community License (`QuestPDF.Settings.License = LicenseType.Community`; lihat `docs/riset/lisensi-dan-batas.md`) | |
| Web API | ASP.NET Core Minimal API + OpenAPI bawaan (`AddOpenApi`, `/openapi/v1.json`) | Bawaan .NET, berjalan di Mac dan Windows; pola sama dengan `SunSaver.Api` |
| Test | xUnit; test API memakai `WebApplicationFactory` (paket `Microsoft.AspNetCore.Mvc.Testing`) | |
| Rilis | `dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true` (sama dengan SunSaver), dibungkus skrip `paket/`. **Terbukti bisa dari Mac** (uji 5 Des 2026: project WinForms di-publish dengan `-p:EnableWindowsTargeting=true` menghasilkan `.exe` Windows). Opsional Inno Setup | |

**Konfigurasi:** `appsettings.json` di samping `.exe` atau env `SIAGAPANAS_PG_CONNECTION`. Repo hanya berisi `appsettings.example.json`; password asli tidak pernah di-commit. Log galat ditulis ke `data/galat.log` (ide SunSaver).

---

## 4. Desain OOP (bahan class diagram di README dan "Desain PBO 20%")

| Kelas | Jenis | Isi penting |
|---|---|---|
| `Pengguna` | abstract | `Id`, `Username`, `Nama`; `protected` `HashPassword`; `abstract bool BolehMengelolaPengguna()`; `virtual IReadOnlyList<Halaman> MenuTersedia()` |
| `Admin`, `Petugas : Pengguna` | turunan | Hak akses dan menu berbeda |
| `Lokasi` | abstract | `Nama`, `Koordinat`, `KelompokRentan`; `abstract IEnumerable<AksiRekomendasi> RekomendasiUntuk(LevelRisiko)`; `virtual int PenyesuaianLevel(Kegiatan?)` |
| `Sekolah`, `Puskesmas`, `TempatKerja`, `LokasiOlahraga : Lokasi` | turunan | Rekomendasi berbeda; `TempatKerja` memperhitungkan intensitas kerja; `LokasiOlahraga` merekomendasikan *cooling break*, pos air, dan pemangkasan durasi |
| `IMetodePenilaian` | interface | `PenilaianRisiko Nilai(PembacaanCuaca, Kegiatan?)`; implementasinya `MetodeHeatIndex` (kegiatan umum) dan `MetodeWbgt` (kegiatan olahraga). Pola *strategy*: metode dipilih sesuai jenis kegiatan. |
| `KalkulatorWbgt` | static | sWBGT dari suhu dan tekanan uap air (§6) |
| `Koordinat` | record | Validasi lat/lon di konstruktor |
| `KelompokRentan`, `Kegiatan`, `Insiden` | class | Property dengan validasi; pengecekan bentrok dan jam aman ada di `PerencanaKegiatan` (Core/Penilaian) |
| `PembacaanCuaca`, `PenilaianRisiko` | record | Data immutable (pola record SunSaver) |
| `KalkulatorHeatIndex` | static | Fungsi murni (pola `Kalkulasi/` SunSaver) |
| `PenilaiRisiko`, `PerencanaKegiatan` | class | Penentuan level dan pencarian jam aman |
| `IPenyediaCuaca` | interface | `OpenMeteoPenyediaCuaca` dan `CachePenyediaCuaca` (decorator untuk offline) |
| `IRepositori<T>` | interface | CRUD async |
| `RepositoriBasis<T>` | abstract | Template method `SimpanAsync → Validasi → SimpanInternalAsync` (pola SunSaver) |
| `HalamanBasis : UserControl`, `DialogBasis : Form` | abstract | Gaya dan penanganan galat seragam (pola `DialogDasar` SunSaver) |

| Pilar | Contoh |
|---|---|
| Encapsulation | Validasi di property dan konstruktor; field koneksi `private`; `HashPassword` `protected` |
| Inheritance | `Pengguna → Admin/Petugas`, `Lokasi → Sekolah/Puskesmas/TempatKerja/LokasiOlahraga`, `HalamanBasis → 7 halaman` |
| Polymorphism | `RekomendasiUntuk()` dan `PenyesuaianLevel()` per jenis lokasi; `IMetodePenilaian` (heat index vs WBGT) dipanggil lewat interface yang sama; `MenuTersedia()` per peran; `IPenyediaCuaca` online atau cache |
| Abstraction | `IPenyediaCuaca`, `IMetodePenilaian`, `IRepositori<T>`, `RepositoriBasis<T>`, `Lokasi` |
| Access modifier | `public`, `private`, `protected`, `internal` (helper SQL di project Data) |

---

## 5. Database (PostgreSQL lokal)

**Pola yang didaur ulang dari skema SunSaver:**

| SunSaver | SiagaPanas |
|---|---|
| `tarif_listrik` (tabel referensi yang di-seed) | `ambang_risiko`, `aksi_rekomendasi` |
| `instalasi` (milik pengguna, CHECK lat/lon) | `lokasi` |
| `riwayat_estimasi` (snapshot, CASCADE) | `penilaian_risiko` |
| `profil` + `auth.users` + RLS | `pengguna` sendiri; hak akses diatur di aplikasi lewat peran |

| Tabel | Kolom utama dan constraint |
|---|---|
| `pengguna` | `id` identity PK, `username` UNIQUE, `password_hash`, `nama`, `peran` CHECK ('admin','petugas'), `aktif`, `dibuat_pada` |
| `lokasi` | `id`, `nama` (1–80), `jenis` CHECK ('sekolah','puskesmas','tempat_kerja','olahraga'), `alamat`, `lat`/`lon` CHECK rentang, `dibuat_oleh` FK, `dibuat_pada`, `diperbarui_pada` |
| `kelompok_rentan` | `id`, `lokasi_id` FK CASCADE, `kategori` CHECK ('anak','lansia','ibu_hamil','penyakit_kronis','pekerja_lapangan'), `jumlah` ≥0, UNIQUE(lokasi_id, kategori) |
| `kegiatan` | `id`, `lokasi_id` FK CASCADE, `nama`, `mulai`, `selesai` (CHECK selesai>mulai), `intensitas` CHECK, `luar_ruang`, `jenis_olahraga` (NULL untuk kegiatan umum; CHECK ('lari','sepak_bola','bersepeda','hiking','lainnya')), `profil_peserta` CHECK ('terlatih','belum_terlatih'), `jumlah_peserta`, `status` CHECK ('terjadwal','dipindah','dibatalkan','selesai') |
| `pembacaan_cuaca` | `id`, `lokasi_id` FK CASCADE, `waktu`, `suhu_c`, `kelembapan` 0–100, `suhu_semu_c`, `indeks_uv`, `diambil_pada`, UNIQUE(lokasi_id, waktu). Riwayat cuaca untuk laporan bulanan; cache offline memakai berkas (§7a). |
| `penilaian_risiko` | `id`, `lokasi_id` FK CASCADE, `kegiatan_id` FK NULL, `waktu`, `metode` CHECK ('heat_index','wbgt'), `nilai_c` (heat index atau WBGT), `level_dasar`, `level_efektif`, `dibuat_pada` |
| `ambang_risiko` | `level` PK 0–4, `nama`, `hi_min_c`, `hi_max_c`, `warna_hex` (untuk heat index) |
| `ambang_wbgt` | `id`, `profil_peserta` CHECK ('terlatih','belum_terlatih'), `level` FK→ambang_risiko, `wbgt_min_c`, `wbgt_max_c`, `aksi_singkat` UNIQUE(profil_peserta, level). Isi: ACSM 2023 Tabel 7, Kategori 3 (`docs/riset/wbgt-acsm-2023.md`) |
| `kota_referensi` | `id`, `nama`, `provinsi`, `lat`/`lon` CHECK rentang; berisi 12 kota (seed) untuk Jelajah Kota |
| `aksi_rekomendasi` | `id`, `jenis_lokasi`, `level` FK, `urutan`, `teks`, `sumber`. Isi: 51 butir bersumber CDC/OSHA/NIOSH/ACSM/Kemenkes (`docs/riset/aksi-rekomendasi.md`) |
| `checklist_aksi` | `id`, `lokasi_id` FK CASCADE, `tanggal`, `aksi_id` FK, `selesai`, `dicentang_oleh` FK, `waktu_centang`, UNIQUE(lokasi_id, tanggal, aksi_id) |
| `insiden` | `id`, `lokasi_id` FK CASCADE, `waktu`, `kategori` CHECK, `jumlah_orang` ≥1, `tindakan`, `dicatat_oleh` FK |

**Objek tambahan:**
- Fungsi CRUD (`st_insert_*`/`st_select_*`/`st_update_*`/`st_delete_*`) untuk tabel utama.
- `fn_ringkasan_bulanan(lokasi_id, tahun, bulan)` dan `fn_jam_berbahaya(...)`.
- Trigger `diperbarui_pada` dan index `(lokasi_id, waktu DESC)`.
- `database/tests/uji_db.sql` menguji constraint dan fungsi, setara `uji_rls.sql` SunSaver.

---

## 6. Logika inti

### Heat index (NOAA/NWS)

T dalam °F, RH dalam %.

1. Rumus sederhana: `HI = 0,5 × (T + 61 + (T − 68) × 1,2 + RH × 0,094)`.
2. Jika rata-rata hasil itu dengan T ≥ 80°F, pakai **regresi Rothfusz**:
   `HI = −42,379 + 2,04901523T + 10,14333127RH − 0,22475541T·RH − 0,00683783T² − 0,05481717RH² + 0,00122874T²·RH + 0,00085282T·RH² − 0,00000199T²·RH²`
   lalu terapkan dua penyesuaian NOAA (RH sangat rendah atau sangat tinggi).
3. Konversi hasilnya ke °C.

`apparent_temperature` dari Open-Meteo hanya disimpan sebagai data pembanding, tidak dipakai untuk menentukan level.

Nilai acuan unit test: 8 titik bagan resmi NWS (`docs/riset/heat-index-nws.md`).

### Level risiko (kategori NOAA)

| Level | Nama | Heat index (°C) |
|---|---|---|
| 0 | Aman | < 26,7 |
| 1 | Waspada | 26,7 – 32,2 |
| 2 | Sangat Waspada | 32,2 – 39,4 |
| 3 | Bahaya | 39,4 – 51,7 |
| 4 | Bahaya Ekstrem | ≥ 51,7 |

Tidak ditemukan kategori heat index resmi BMKG/Kemenkes (`docs/riset/kategori-panas-indonesia.md`), jadi kategori NOAA dipakai. Untuk tempat kerja, Permenaker 5/2018 memuat batas WBGT kerja sebagai rujukan tambahan.

### WBGT untuk kegiatan olahraga

- **Rumus pendekatan (sWBGT, dipakai Biro Meteorologi Australia):** `WBGT ≈ 0,567·T + 0,393·e + 3,94`, dengan T = suhu udara (°C) dan e = tekanan uap air (hPa) = `RH/100 × 6,105 × exp(17,27·T / (237,7 + T))` ([arXiv 2025](https://arxiv.org/pdf/2509.17526), [Wikipedia](https://en.wikipedia.org/wiki/Wet-bulb_globe_temperature)).
- **Keterbatasan (wajib ditulis di halaman Tentang):** rumus ini mengasumsikan radiasi cukup tinggi dan angin lemah. Hasilnya cenderung terlalu tinggi saat mendung, berangin, atau matahari rendah, dan sedikit terlalu rendah saat terik dengan kelembapan rendah. Untuk keputusan keselamatan, ini adalah **perkiraan konservatif**, bukan pengganti alat ukur WBGT di lapangan.
- **Ambang aksi:** ACSM 2023 Expert Consensus Statement, Tabel 7, Kategori wilayah 3 (iklim lembap subtropis/tropis; `docs/riset/wbgt-acsm-2023.md`). WBGT dibulatkan 1 desimal, batas tercetak inklusif. **Belum terlatih/belum aklimatisasi:** ≤18,3 normal; 18,4–25,6 tambah istirahat; 25,7–27,8 kurangi intensitas dan durasi; 27,9–30,0 istirahat:kerja 1:1; ≥30,1 batalkan. **Terlatih/aklimatisasi:** ≤25,6 normal; 25,7–27,8 tambah istirahat; 27,9–30,0 durasi <2 jam; 30,1–32,2 maks. 1 jam; ≥32,3 batalkan. Corrigendum ACSM (Curr Sports Med Rep 22(4):132–133, DOI 10.1249/JSR.0000000000001048) meralat versi 2021; Tabel 7 yang dipakai berasal dari artikel pengganti 2023. Isi ralat belum dibaca langsung (berbayar), jadi perubahan pada Tabel 7, jika ada, belum terverifikasi (`docs/riset/wbgt-acsm-2023.md`).
- **Pemilihan metode:** kegiatan dengan `jenis_olahraga` terisi memakai `MetodeWbgt`; selain itu memakai `MetodeHeatIndex`. Dashboard lokasi umum tetap menampilkan heat index.
- **Perubahan 5 Des 2026 (disetujui pemilik): WBGT siang/malam.** sWBGT murni membuat malam lembap Indonesia hampir selalu "batalkan", karena rumusnya mengasumsikan ada radiasi matahari. Maka `KalkulatorWbgt` memilih rumus per jam:
  - Jam bermatahari, yaitu radiasi langsung (DNI) ≥ 120 W/m² (batas *sunshine* WMO), **atau radiasi tidak diketahui** (pilihan konservatif): sWBGT BoM seperti di atas.
  - Jam lainnya: **WBGT teduh** `0,7·Tw + 0,3·T`, turunan rumus ISO 7243 tanpa beban surya dengan asumsi suhu bola hitam ≈ suhu udara. Tw (suhu bola basah) dihitung dengan rumus Stull (2011).
  - DNI diambil dari Open-Meteo (`direct_normal_irradiance`). Ambang aksi ACSM tidak berubah.
  - Keterbatasan: koefisien Stull dikonfirmasi dari sumber sekunder (makalah AMS terblokir), dan Tw psikrometrik dipakai sebagai pengganti Tnw tanpa koreksi bias. Detail dan contoh hitung: `docs/riset/wbgt-teduh.md`. Ditulis juga di halaman Tentang.

### Level efektif

`min(4, level_dasar + 1)` jika lokasi punya kelompok rentan dan level_dasar ≥ 1, atau jika kegiatan luar ruang ber-intensitas berat. Aturan ini bisa diatur per jenis lokasi.

Kelompok rentan (lansia, bayi dan anak, ibu hamil, penyakit kronis) dan pekerja berat luar ruang diakui lebih berisiko oleh WHO dan CDC. Besaran +1 level adalah keputusan desain konservatif SiagaPanas, sejalan secara kualitatif dengan NWS HeatRisk dan saran NIOSH, tetapi bukan aturan baku dari sumber mana pun (`docs/riset/kelompok-rentan.md`, disetujui pemilik 5 Des 2026).

### Jam aman terdekat

Cari jendela waktu pertama sepanjang durasi kegiatan yang semua jamnya `level_efektif ≤ 1`, mulai dari hari yang sama lalu hari berikutnya. Jika tidak ada, sarankan kegiatan dipindah ke dalam ruang.

---

## 7. Web API

### 7a. API yang dipakai (Open-Meteo)

- **Prakiraan:** `https://api.open-meteo.com/v1/forecast?latitude=..&longitude=..&hourly=temperature_2m,relative_humidity_2m,apparent_temperature,uv_index,direct_normal_irradiance&forecast_days=7&past_days=..&timezone=Asia/Jakarta`
- **Geocoding:** `https://geocoding-api.open-meteo.com/v1/search?name=..&language=id&count=5`. SunSaver memakai Nominatim; boleh dipilih salah satu.
- **Kondisi saat ini:** parameter `current=temperature_2m,relative_humidity_2m,apparent_temperature,uv_index` pada endpoint yang sama, dipanggil ulang tiap 10 menit saat Dashboard terbuka (timer, tanpa memblokir UI).
- **Jelajah Kota:** Open-Meteo menerima beberapa koordinat sekaligus (`latitude=a,b,c&longitude=x,y,z`), jadi 12 kota cukup 1 request. Hasilnya di-cache di disk atau DB seperti SunSaver.
- Tanpa API key. Batas: 600/menit, 5.000/jam, 10.000/hari, nonkomersial, atribusi CC BY 4.0 wajib (`docs/riset/lisensi-dan-batas.md`).
- Hasil di-UPSERT ke `pembacaan_cuaca`. Jika request gagal atau timeout (10 detik), aplikasi memakai data terakhir dan menampilkan label "Data terakhir: …".
- Catatan implementasi (5 Des 2026): data langsung di-UPSERT ke `pembacaan_cuaca` sebagai riwayat (dipakai laporan bulanan), sedangkan cadangan saat Open-Meteo gagal dibaca dari cache berkas (`CacheBerkasCuaca` di folder `data`), dengan label "Data terakhir: …". Mode data contoh mengganti penyedia cuaca; login dan data lokasi tetap butuh PostgreSQL.

### 7b. API yang disediakan (`SiagaPanas.Api`)

Nilai tambahnya: perhitungan risiko panas SiagaPanas bisa dipakai aplikasi lain (situs sekolah, papan info, bot) tanpa membuka aplikasi desktop. Ini menjawab "tambahkan layanan web api untuk memperoleh nilai tambah" (Modul 10 hlm. 12).

| Endpoint | Isi |
|---|---|
| `GET /api/kesehatan` | Status dan waktu server |
| `GET /api/kota` | 12 kota referensi (dari `kota_referensi`) |
| `GET /api/risiko?lat=&lon=&rentan=` | Prakiraan per jam 7 hari: suhu, kelembapan, heat index, level dasar dan efektif |
| `GET /api/wbgt?lat=&lon=&profil=terlatih\|belum_terlatih` | WBGT per jam (sWBGT saat bermatahari, WBGT teduh saat tidak) beserta aksi (normal / batasi / sangat batasi / batalkan) |
| `GET /api/jam-aman?lat=&lon=&mulai=&durasi_jam=&profil=` | Saran jam aman terdekat; `profil` diisi untuk kegiatan olahraga |
| `GET /api/jelajah` | Peringkat risiko 12 kota minggu ini |

Batasan desain:
- **Read-only, tanpa login, hanya data publik.** Lokasi milik pengguna, kegiatan, checklist, dan insiden tidak dibuka lewat API, jadi tidak perlu autentikasi.
- Validasi input: rentang lat/lon, `durasi_jam` 1–12, profil hanya dua nilai yang sah; input salah dijawab `400` dengan pesan berbahasa Indonesia.
- Connection string dibaca dari env `SIAGAPANAS_PG_CONNECTION`, sama dengan aplikasi desktop.
- **Aplikasi desktop tidak bergantung pada API.** App memanggil Core langsung, jadi demo tetap jalan walaupun API tidak dinyalakan.

---

## 8. Isi GitHub akhir (deliverable, mengikuti susunan README SunSaver)

Repo publik `SiagaPanas`. Branch kerja diberi nama NIU dan digabung ke `main` lewat PR. NIU 543697, branch kerja `543697`.

README berisi, berurutan:
1. Identitas: nama produk, tagline, nama, NIU, peran (kamu memegang architect, backend, dan frontend).
2. Class diagram (gambar) dan ERD (gambar), dua-duanya sesuai kode akhir.
3. Deskripsi singkat dan tabel **"Fitur dokumen ide → implementasi"** (format seperti SunSaver).
4. Daftar halaman dan alurnya.
5. Struktur folder.
6. Cara menjalankan dan build `.exe`.
7. Setup database (urutan `setup.sql → functions.sql → seed.sql`) dan isi connection string.
8. **Informasi akses demo**: akun demo Admin dan Petugas (dari `seed.sql`, bukan password pribadi).
9. **Dokumentasi singkat penggunaan**: langkah per halaman dengan screenshot.
10. **Mekanisme demo**: persiapan H-1, skenario, rencana cadangan (§10).
11. Metodologi dan referensi (sama dengan halaman Tentang).
12. Catatan progres (checklist).

Selain README:
- `_config.yml` untuk GitHub Pages.
- **`PANDUAN_PENGGUNAAN.md`** (panduan sederhana Modul 10, susunannya seperti milik SunSaver):
  1. Instalasi dari zip Release (±2 menit).
  2. Konfigurasi PostgreSQL: urutan skrip SQL dan isi connection string.
  3. Cara memakai aplikasi, satu paragraf per halaman, dengan akun demo.
  4. Web API: cara menjalankan dan contoh request.
  5. Membangun dari sumber.
- **`paket/`** (kemasan Modul 10):
  - `buat-paket.ps1` (Windows) dan `buat-paket.sh` (Mac) mem-publish App dan Api sebagai single-file `win-x64`.
  - Skrip itu juga menyalin `database/*.sql`, `PANDUAN_PENGGUNAAN.md`, `Jalankan-SiagaPanas.bat`, dan `Jalankan-API.bat`, lalu membungkus semuanya menjadi `dist/SiagaPanas-1.0.zip`.
- **`docs/uji-blackbox.md`** (uji Modul 10, format Lab 10.2):
  - Kepala tabel: nama aplikasi, tanggal pengujian, penguji.
  - Kolom: No., halaman yang diuji, aksi aktor, reaksi sistem (benar / salah), hasil (Sesuai / Tidak Sesuai).
  - Isi minimal: kasus positif dan negatif untuk setiap halaman dan dialog, plus setiap endpoint API.
  - Dijalankan pada build Release di Windows. Format sesuai `MODUL 10 - FIX.pdf` hlm. 4–6 dan 11: kepala (Tanggal Pengujian, Nama Aplikasi, Tester), kolom No., Halaman Yang Diuji, Aksi Aktor, Reaksi Sistem (Benar / Salah), Hasil (Sesuai ( ) / Tidak Sesuai ( )), dikelompokkan per bagian.
- **GitHub Release v1.0** berisi `SiagaPanas-1.0.zip`. Ini juga mencakup "informasi akses untuk demo produk".

---

## 9. Task list proyek akhir

Satu fase diakhiri satu PR ke `main` dengan deskripsi singkat. Commit kecil dan sering; jangan menumpuk semua kode di minggu terakhir seperti SunSaver.

Label tempat kerja: **[Mac]** seluruhnya di Mac; **[Mac + Windows]** kode di Mac, menjalankan dan menguji UI di laptop Windows .

### Fase 0: Persiapan [Mac]
- [x] Mac: .NET 10 SDK (sudah ada), Docker untuk PostgreSQL 17/18. Laptop Windows disiapkan saat sesi UI pertama
- [x] Repo `SiagaPanas` (publik), branch NIU, `.gitignore`, `.gitattributes`, README kerangka, `_config.yml`
- [x] Solution dengan 5 project (§3), lalu `Program.cs` yang membuka form kosong
- **Selesai jika:** semua project ter-build di Mac (App dengan `-p:EnableWindowsTargeting=true`), `dotnet test` hijau, Pages aktif

### Fase 1: Core [Mac]
- [x] Model domain dan pilar OOP (§4)
- [x] `KalkulatorHeatIndex`, `KalkulatorWbgt`, `MetodeHeatIndex`/`MetodeWbgt`, `PenilaiRisiko`, `PerencanaKegiatan` beserta unit test (nilai acuan NWS, contoh hitung sWBGT, batas level per profil peserta, jam aman ada/tidak ada)
- [x] `OpenMeteoPenyediaCuaca`, geocoding, `CachePenyediaCuaca`
- **Selesai jika:** semua test hijau dan layanan cuaca mengembalikan data asli

### Fase 2: Database [Mac]
- [x] `setup.sql`, `functions.sql`, `seed.sql` (akun demo, 3 lokasi contoh, data cuaca contoh)
- [x] `tests/uji_db.sql`
- [x] ERD (gambar) untuk README
- **Selesai jika:** DB bisa dibuat ulang dari nol dengan `psql -f` (PostgreSQL di Docker) dan uji lulus

### Fase 3: Data layer [Mac]
- [x] `RepositoriBasis<T>` dan repositori per tabel (memanggil fungsi DB, terparameter)
- [x] Login dengan PBKDF2
- **Selesai jika:** CRUD semua tabel jalan dari test integrasi

### Fase 3b: Web API [Mac]
- [x] Project `SiagaPanas.Api` dengan 6 endpoint (§7b), OpenAPI bawaan, validasi input
- [x] Test API dengan `WebApplicationFactory` (berhasil dan input salah per endpoint), file `SiagaPanas.Api.http`
- **Selesai jika:** `dotnet test` hijau dan `curl` ke `/api/risiko` dan `/api/jam-aman` mengembalikan data asli

### Fase 4: UI kerangka [Mac + Windows]
- [x] `Tema`, kontrol dasar (tombol, kartu, snackbar), `HalamanBasis`, `DialogBasis`
- [x] Shell utama dengan sidebar sesuai `MenuTersedia()`, Dialog Masuk, Dialog Pengaturan (uji koneksi)
- **Selesai jika:** login lalu berpindah ke 7 halaman (masih kosong)

### Fase 5: Halaman inti [Mac + Windows]
- [x] H2 Lokasi Saya (CRUD dan kelompok rentan, validasi, peringatan perubahan belum disimpan)
- [x] H1 Dashboard (kartu kondisi saat ini dengan refresh 10 menit, kartu level, grafik ScottPlot)
- [x] H3 Jadwal Kegiatan (field jenis olahraga dan profil peserta, cek bentrok sesuai metode, **Sarankan jam aman**)
- [x] H7 Tentang
- **Selesai jika:** alur "tambah lokasi → lihat risiko → jadwalkan kegiatan → dapat saran" lancar

### Fase 6: Halaman pelengkap [Mac + Windows]
- [x] H4 Aksi & Insiden: tab Checklist Harian (isi `aksi_rekomendasi` bersumber) dan tab Insiden
- [x] H5 Jelajah Kota (seed `kota_referensi`, 1 request multi-koordinat, tabel peringkat dan grafik, klik dua kali untuk tambah sebagai lokasi)
- [x] H6 Laporan dan Ekspor PDF
- [x] Kelola pengguna (Admin) di Dialog Pengaturan
- **Selesai jika:** login sebagai Petugas hanya melihat menu yang diizinkan

### Fase 7: Ketahanan, kemasan, dan uji black-box [Mac + Windows]
- [x] [Mac] Mode offline (logika cache), log galat, pesan error ramah, semua teks UTF-8
- [x] [Mac] Skrip `paket/` (§8): publish App + Api single-file, salin SQL, panduan, dan `.bat`, lalu zip
- [x] [Mac] Susun tabel kasus uji black-box di `docs/uji-blackbox.md` (positif dan negatif per halaman, dialog, dan endpoint)
- [x] [Windows] Jalankan uji black-box pada build Release dari zip paket, isi kolom reaksi sistem dan hasil
- [x] [Windows] Uji mode offline (cabut internet saat aplikasi jalan) dan uji instalasi bersih dari zip mengikuti `PANDUAN_PENGGUNAAN.md`
- [x] GitHub Release v1.0 berisi `SiagaPanas-1.0.zip`
- **Selesai jika:** semua baris uji black-box "Sesuai" (atau galatnya tercatat dan diperbaiki), dan orang lain bisa menjalankan aplikasi hanya dari Release dan panduan

### Fase 8: Dokumentasi [Mac + Windows untuk screenshot]
- [x] README lengkap (§8), class diagram dan ERD sesuai kode akhir, screenshot tiap halaman
- [x] `PANDUAN_PENGGUNAAN.md` (§8)
- [x] Pages aktif dan menampilkan README
- **Selesai jika:** ketiga butir rubrik dokumentasi terpenuhi (Git, info akses demo, panduan singkat) dan keempat butir MVP Modul 10 punya bukti di repo

### Fase 9: Persiapan responsi [Mac + Windows untuk gladi]
- [ ] Skrip demo dan rekaman video demo dengan OBS (§10). Rekaman per adegan selesai 6 Des; tinggal penyuntingan
- [x] Slide singkat (masalah, solusi, arsitektur, OOP, database, demo, keterbatasan)
- [ ] Latihan pertanyaan (§10). Bank pertanyaan dan jawaban sudah disiapkan
- [ ] Responsi Selasa, 9 Des 2026: video demo, lalu presentasi PPT, lalu tanya jawab

---

## 10. Mekanisme demo & pertanyaan penguji

**Format responsi: Selasa, 9 Des 2026.** Demo aplikasi berupa **video rekaman** (direkam dengan OBS di laptop Windows, mengikuti skenario di bawah), lalu presentasi PPT dan tanya jawab (keputusan pemilik 5–6 Des 2026; semula live demo).

### Persiapan H-1
- Jalankan `seed.sql` dari nol.
- Buka Dashboard untuk semua lokasi dan buka Jelajah Kota sampai 12 kota termuat, agar cache cuaca terisi.
- Catat satu skenario hari panas. Jika cuaca saat demo kebetulan sejuk, aktifkan **data contoh** (mode offline) yang berisi hari dengan level Bahaya.

### Skenario (±7–10 menit)
1. Masuk sebagai Admin.
2. Tambah lokasi lewat pencarian nama, lalu isi kelompok rentan.
3. Dashboard menunjukkan kondisi saat ini, level, dan grafik 7 hari.
   Buka Jelajah Kota untuk melihat kota mana yang paling berisiko minggu ini, lalu klik dua kali satu kota untuk menambahkannya sebagai lokasi.
4. Jadwalkan upacara pukul 10.00. Muncul bentrok; klik **Sarankan jam aman**.
   Lalu jadwalkan **fun run 5K pukul 15.00** di lokasi Lapangan Olahraga dengan peserta *belum terlatih*. Penilaian memakai WBGT dan muncul "batalkan". Ubah profil menjadi *terlatih*: pukul 15.00 tetap "batalkan" karena WBGT sore (±35 °C pada data contoh) melewati ambang batal kedua profil. Perbedaan ambang terlihat lewat *Sarankan jam aman*: profil terlatih mendapat jendela pagi buta (±05.00), sedangkan belum terlatih sering tidak mendapat jam aman.
5. Keluar, lalu masuk sebagai Petugas. Isi checklist dan catat insiden.
6. Masuk sebagai Admin lagi. Buka laporan bulanan, lalu Ekspor PDF.
7. Cabut internet. Aplikasi tetap jalan dengan label "Data terakhir".
8. Buka halaman Tentang (rumus dan referensi), lalu tunjukkan class diagram dan ERD.
9. (±1 menit) Jalankan `Jalankan-API.bat`, buka `/api/jam-aman?...` di browser untuk lokasi yang sama, dan tunjukkan sarannya sama dengan di aplikasi. Lalu tunjukkan `docs/uji-blackbox.md` sebagai bukti pengujian.

### Rencana cadangan

| Masalah | Solusi |
|---|---|
| Internet putus | Mode offline (data cache atau data contoh) |
| PostgreSQL tidak jalan saat perekaman | Jalankan ulang `setup.sql`, lalu rekam ulang bagian itu |
| Aplikasi galat | Lihat `data/galat.log`, lalu buka ulang |

### Pertanyaan yang kemungkinan muncul
1. Kenapa ini termasuk Climate Action?
2. Dari mana rumus dan ambang heat index? Kenapa bukan `apparent_temperature`?
2b. Kenapa olahraga memakai WBGT dan bukan heat index? Apa keterbatasan rumus sWBGT?
2c. Kenapa desktop, padahal pelaku olahraga memakai HP? (Sasarannya penyelenggara yang merencanakan di PC; mobile sebagai pengembangan berikutnya.)
3. Tunjukkan inheritance dan polymorphism di kode. Kapan memakai `abstract` dan kapan `interface`?
4. Kenapa level naik jika ada kelompok rentan?
5. Bagaimana kalau API mati?
6. Bagaimana mencegah SQL injection? Kenapa memakai fungsi di database?
7. Jelaskan relasi di ERD dan alasan memakai ON DELETE CASCADE.
8. Apa bedanya dengan SunSaver atau aplikasi cuaca biasa?
9. Apa keterbatasan aplikasi ini dan rencana pengembangannya?
10. Kenapa membuat Web API sendiri, padahal sudah memakai Open-Meteo? (Open-Meteo memberi data mentah; SiagaPanas.Api memberi hasil olahan seperti level risiko, WBGT, dan jam aman untuk aplikasi lain.) Kenapa API-nya tanpa login?
11. Bagaimana kamu menguji aplikasimu? (unit test Core, uji SQL, test API, uji black-box format Lab 10.2)
12. Bagaimana cara orang lain memasang aplikasimu? (zip Release + `PANDUAN_PENGGUNAAN.md`)

---

## 11. Placeholder terbuka

Sudah terjawab (5 Des 2026, lihat `docs/riset/`): NIU, perangkat Windows, kategori resmi Indonesia (tidak ada → NOAA), sumber `aksi_rekomendasi`, 12 kota, ambang WBGT ACSM 2023, nilai acuan NWS, lisensi QuestPDF dan batas Open-Meteo, format tabel black-box.

Diputuskan (5 Des 2026): responsi 9 Des 2026 (video demo → PPT → tanya jawab); worksheet MVP Modul 10 terlewat, jadi bukti MVP cukup di repo: GitHub Release v1.0 berisi zip paket, `PANDUAN_PENGGUNAAN.md`, dan tabel uji black-box `docs/uji-blackbox.md` (tetap dikerjakan).

Diisi dari riset dan disetujui (5 Des 2026): corrigendum ACSM (§6, isi ralat belum terverifikasi), pesaing Garmin/Strava (§1), rujukan kelompok rentan (§6, besaran +1 tetap keputusan desain).

Tidak ada placeholder terbuka. Pesaing selain Garmin/Strava diisi dari `docs/riset/pesaing-lain.md` (8 Des 2026); baris BMKG tetap ditandai belum terverifikasi penuh.
