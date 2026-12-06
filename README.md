# SiagaPanas

**Perencana risiko panas ekstrem** untuk sekolah, puskesmas, tempat kerja, dan penyelenggara olahraga/outdoor.
Junior Project (Pemrograman Berorientasi Objek), Departemen Teknik Elektro dan Teknologi Informasi, Universitas Gadjah Mada.

| | |
|---|---|
| Nama | Naufal Dzaky |
| NIU | 543697 |
| Peran | Architect, backend, frontend |
| Tema | Climate Action (SDG 13.1, adaptasi bahaya iklim) |

## Daftar isi

1. [Deskripsi dan fitur](#1-deskripsi-dan-fitur)
2. [Class diagram dan ERD](#2-class-diagram-dan-erd)
3. [Halaman dan alur](#3-halaman-dan-alur)
4. [Struktur folder](#4-struktur-folder)
5. [Cara menjalankan dan membangun](#5-cara-menjalankan-dan-membangun)
6. [Setup database](#6-setup-database)
7. [Informasi akses demo](#7-informasi-akses-demo)
8. [Dokumentasi singkat penggunaan](#8-dokumentasi-singkat-penggunaan)
9. [Web API](#9-web-api)
10. [Mekanisme demo](#10-mekanisme-demo)
11. [Metodologi dan referensi](#11-metodologi-dan-referensi)
12. [Pengujian](#12-pengujian)
13. [Catatan progres](#13-catatan-progres)

---

## 1. Deskripsi dan fitur

SiagaPanas adalah aplikasi desktop Windows (C# WinForms, .NET 10, PostgreSQL) untuk admin sekolah, puskesmas, tempat kerja, dan penyelenggara olahraga atau kegiatan outdoor. Aplikasi ini **merencanakan dan mencatat respons terhadap panas ekstrem**:

- mengambil prakiraan suhu dan kelembapan dari Open-Meteo, lalu menghitung **heat index** untuk kegiatan umum dan **WBGT** untuk kegiatan olahraga;
- membedakan ambang risiko olahraga antara peserta terlatih dan belum terlatih (ACSM 2023);
- menaikkan level risiko bila di lokasi ada kelompok rentan;
- memperingatkan kegiatan luar ruang yang jatuh di jam berbahaya dan menyarankan jam aman;
- menyediakan checklist aksi, pencatatan insiden, dan laporan bulanan (ekspor PDF);
- menyediakan Web API kecil read-only (`SiagaPanas.Api`) agar hasil perhitungan bisa dipakai aplikasi lain.

Alur kode: **Halaman (App) → Layanan (Core) → Repositori (Data) → PostgreSQL**. UI tidak menulis SQL; akses data lewat fungsi `st_*` di database dengan query terparameter.

### Fitur dokumen ide → implementasi

Kolom status memakai istilah: **Selesai** = kode ada, ter-build, dan (untuk Core/Data/API) lulus test; **UI belum diuji** = halaman ter-build di Mac tetapi belum pernah dijalankan di Windows (uji menunggu sesi Windows).

| Fitur (dokumen ide) | Implementasi (halaman / kelas / tabel) | Status |
|---|---|---|
| Heat index dari prakiraan Open-Meteo | `KalkulatorHeatIndex`, `MetodeHeatIndex`, `OpenMeteoPenyediaCuaca`; tabel `pembacaan_cuaca`, `ambang_risiko` | Selesai (unit test) |
| WBGT untuk olahraga, ambang per profil peserta | `KalkulatorWbgt`, `MetodeWbgt`, `AmbangWbgtBawaan`; tabel `ambang_wbgt` | Selesai (unit test) |
| Level naik bila ada kelompok rentan | `AturanLevel.Efektif`, `Lokasi.PenyesuaianLevel`, `KelompokRentan`; tabel `kelompok_rentan` | Selesai (unit test) |
| Kegiatan bentrok dan saran jam aman | `PerencanaKegiatan`, `LayananRisiko`; H3 `JadwalKegiatanHalaman`; tabel `kegiatan`, `penilaian_risiko` | Kode selesai; UI belum diuji |
| Dashboard kondisi saat ini dan grafik 7 hari | H1 `DashboardHalaman`, `LayananRisiko`, `fn_jam_berbahaya` | Kode selesai; UI belum diuji |
| Kelola lokasi dan kelompok rentan, cari nama → koordinat | H2 `LokasiSayaHalaman`, `OpenMeteoGeocoder`, `RepositoriLokasi`; tabel `lokasi` | Kode selesai; UI belum diuji |
| Checklist harian per lokasi dan level | H4 `AksiInsidenHalaman` (tab Checklist), `RepositoriChecklist`; tabel `aksi_rekomendasi`, `checklist_aksi` | Kode selesai; UI belum diuji |
| Pencatatan insiden | H4 (tab Insiden), `Insiden`, `RepositoriInsiden`; tabel `insiden` | Kode selesai; UI belum diuji |
| Jelajah 12 kota | H5 `JelajahKotaHalaman`, `LayananJelajah`; tabel `kota_referensi` | Kode selesai; UI belum diuji |
| Laporan bulanan dan ekspor PDF | H6 `LaporanHalaman`, `PembuatPdfLaporan` (QuestPDF), `RepositoriLaporan`, `fn_ringkasan_bulanan` | PDF sudah dirender di Mac; UI belum diuji |
| Login dua peran, password PBKDF2 | D1 `DialogMasuk`, `LayananAkun`, `PasswordHasher`, `Admin`/`Petugas`; tabel `pengguna` | Core selesai (test); UI belum diuji |
| Koneksi DB, mode offline, kelola pengguna | D2 `DialogPengaturan`, `CachePenyediaCuaca`, `DataContohCuaca` | Logika offline selesai (test); UI belum diuji |
| Halaman Tentang (metodologi, atribusi, disclaimer) | H7 `TentangHalaman` | Kode selesai; UI belum diuji |
| Web API read-only | `SiagaPanas.Api` (6 endpoint, OpenAPI) | Selesai (test dan smoke test di Mac) |
| Kemasan instalasi | `paket/buat-paket.sh` / `.ps1`, `Jalankan-*.bat` | Publish `.exe` dari Mac terbukti; GitHub Release v1.0 belum dibuat |
| Uji black-box (format Lab 10.2) | [`docs/uji-blackbox.md`](docs/uji-blackbox.md) | Tabel kasus disusun; kolom hasil diisi di Windows |

---

## 2. Class diagram dan ERD

Diagram ditulis dengan Mermaid (tampil otomatis di GitHub). Nama kelas dan tabel diambil dari kode di `src/` dan `database/setup.sql`; kelas kecil (record data, enum, helper) tidak semuanya digambar.

### Class diagram

Pilar OOP yang tampak: **inheritance** (`Pengguna`, `Lokasi`, `RepositoriBasis<T>`, `HalamanBasis`), **abstraction/interface** (`IMetodePenilaian`, `IPenyediaCuaca`, `IRepositori<T>`), **polymorphism** (rekomendasi dan penyesuaian level per jenis lokasi, menu per peran, metode penilaian dan penyedia cuaca dipanggil lewat interface), dan **encapsulation** (validasi di properti, `HashPassword` `protected`).

```mermaid
classDiagram
    direction LR

    %% Pengguna: pewarisan dan polimorfisme hak akses
    class Pengguna {
        <<abstract>>
        +int Id
        +string Username
        +string Nama
        +bool Aktif
        #string HashPassword
        +Peran Peran*
        +VerifikasiPassword(string) bool
        +BolehMengelolaPengguna()* bool
        +BolehMengubahLokasi()* bool
        +MenuTersedia() IReadOnlyList~HalamanId~
    }
    class Admin
    class Petugas
    Pengguna <|-- Admin
    Pengguna <|-- Petugas

    %% Lokasi: pewarisan dan polimorfisme rekomendasi
    class Lokasi {
        <<abstract>>
        +int Id
        +string Nama
        +Koordinat Koordinat
        +JenisLokasi Jenis*
        +PunyaKelompokRentan bool
        #RekomendasiBawaan(LevelRisiko)* IReadOnlyList~string~
        +RekomendasiUntuk(LevelRisiko, katalog) IReadOnlyList~string~
        +PenyesuaianLevel(Kegiatan) int
    }
    class Sekolah
    class Puskesmas
    class TempatKerja
    class LokasiOlahraga
    Lokasi <|-- Sekolah
    Lokasi <|-- Puskesmas
    Lokasi <|-- TempatKerja
    Lokasi <|-- LokasiOlahraga

    class Koordinat {
        <<record>>
        +double Lat
        +double Lon
    }
    class KelompokRentan {
        <<record>>
        +KategoriRentan Kategori
        +int Jumlah
    }
    class Kegiatan {
        +string Nama
        +DateTime Mulai
        +DateTime Selesai
        +Intensitas Intensitas
        +JenisOlahraga? JenisOlahraga
        +ProfilPeserta? ProfilPeserta
        +bool AdalahOlahraga
    }
    class Insiden {
        +KategoriInsiden Kategori
        +int JumlahOrang
    }
    Lokasi o-- Koordinat
    Lokasi o-- "0..*" KelompokRentan
    Kegiatan ..> Lokasi : LokasiId
    Insiden ..> Lokasi : LokasiId

    %% Penilaian risiko: strategy
    class IMetodePenilaian {
        <<interface>>
        +JenisMetode Jenis
        +Nilai(PembacaanCuaca, Lokasi, Kegiatan) PenilaianRisiko
    }
    class MetodeHeatIndex
    class MetodeWbgt
    IMetodePenilaian <|.. MetodeHeatIndex
    IMetodePenilaian <|.. MetodeWbgt
    class KalkulatorHeatIndex {
        <<static>>
        +HitungC(tC, rh) double
    }
    class KalkulatorWbgt {
        <<static>>
        +HitungC(tC, rh, radiasiLangsung) double
    }
    class AturanLevel {
        <<static>>
        +Efektif(dasar, Lokasi, Kegiatan) LevelRisiko
    }
    class PemilihMetode {
        +Untuk(Kegiatan) IMetodePenilaian
    }
    class PenilaiRisiko {
        +Nilai(PembacaanCuaca, Lokasi, Kegiatan) PenilaianRisiko
        +NilaiSemua(...) IReadOnlyList~PenilaianRisiko~
    }
    class PerencanaKegiatan {
        +CekBentrok(...) HasilCekKegiatan
        +SarankanJamAman(...) DateTime?
    }
    MetodeHeatIndex ..> KalkulatorHeatIndex
    MetodeWbgt ..> KalkulatorWbgt
    MetodeHeatIndex ..> AturanLevel
    MetodeWbgt ..> AturanLevel
    PemilihMetode o-- IMetodePenilaian
    PenilaiRisiko --> PemilihMetode
    PerencanaKegiatan --> PenilaiRisiko

    %% Cuaca: decorator
    class IPenyediaCuaca {
        <<interface>>
        +PrakiraanPerJamAsync(Koordinat, hari) Task~HasilPrakiraan~
        +KondisiSaatIniAsync(Koordinat) Task~KondisiSaatIni~
        +PrakiraanBanyakAsync(daftar, hari) Task
    }
    class OpenMeteoPenyediaCuaca
    class CachePenyediaCuaca
    class DataContohCuaca
    IPenyediaCuaca <|.. OpenMeteoPenyediaCuaca
    IPenyediaCuaca <|.. CachePenyediaCuaca
    IPenyediaCuaca <|.. DataContohCuaca
    CachePenyediaCuaca o-- IPenyediaCuaca : inner

    %% Layanan (Core)
    class LayananRisiko {
        +PrakiraanRisikoAsync(...) Task~HasilRisiko~
        +KondisiSaatIniAsync(Lokasi) Task~HasilKondisi~
        +CekKegiatanAsync(...) Task~HasilCekKegiatan~
        +SarankanJamAmanAsync(...) Task~DateTime?~
    }
    class LayananJelajah
    class LayananAkun {
        +MasukAsync(username, password) Task~HasilMasuk~
    }
    LayananRisiko --> IPenyediaCuaca
    LayananRisiko --> PenilaiRisiko
    LayananRisiko --> PerencanaKegiatan
    LayananJelajah --> IPenyediaCuaca
    LayananAkun --> IRepositoriPengguna
    LayananAkun ..> Pengguna

    %% Repositori: kontrak di Core, implementasi di Data
    class IRepositori~T~ {
        <<interface>>
        +SemuaAsync() Task
        +AmbilAsync(id) Task
        +SimpanAsync(T) Task~int~
        +HapusAsync(id) Task
    }
    class IRepositoriPengguna {
        <<interface>>
    }
    class IRepositoriLokasi {
        <<interface>>
    }
    class IRepositoriKegiatan {
        <<interface>>
    }
    class IRepositoriInsiden {
        <<interface>>
    }
    IRepositori~T~ <|-- IRepositoriPengguna
    IRepositori~T~ <|-- IRepositoriLokasi
    IRepositori~T~ <|-- IRepositoriKegiatan
    IRepositori~T~ <|-- IRepositoriInsiden
    class RepositoriBasis~T~ {
        <<abstract>>
        +SimpanAsync(T) Task~int~
        #Validasi(T)*
        #InsertInternalAsync(T)*
        #UpdateInternalAsync(T)*
    }
    IRepositori~T~ <|.. RepositoriBasis~T~
    RepositoriBasis~T~ <|-- RepositoriPengguna
    RepositoriBasis~T~ <|-- RepositoriLokasi
    RepositoriBasis~T~ <|-- RepositoriKegiatan
    RepositoriBasis~T~ <|-- RepositoriInsiden
    IRepositoriPengguna <|.. RepositoriPengguna
    IRepositoriLokasi <|.. RepositoriLokasi
    IRepositoriKegiatan <|.. RepositoriKegiatan
    IRepositoriInsiden <|.. RepositoriInsiden

    %% UI (App)
    class HalamanBasis {
        <<abstract>>
        +string Judul*
        +MuatAsync()* Task
    }
    class DialogBasis {
        <<abstract>>
    }
    class PabrikHalaman {
        <<static>>
        +Buat(HalamanId, KonteksAplikasi) HalamanBasis
    }
    HalamanBasis <|-- DashboardHalaman
    HalamanBasis <|-- LokasiSayaHalaman
    HalamanBasis <|-- JadwalKegiatanHalaman
    HalamanBasis <|-- AksiInsidenHalaman
    HalamanBasis <|-- JelajahKotaHalaman
    HalamanBasis <|-- LaporanHalaman
    HalamanBasis <|-- TentangHalaman
    DialogBasis <|-- DialogMasuk
    DialogBasis <|-- DialogPengaturan
    PabrikHalaman ..> HalamanBasis
```

### ERD

12 tabel di `database/setup.sql`. `ON DELETE CASCADE` dari `lokasi` ke data turunannya; referensi ke `pengguna` memakai `SET NULL` agar riwayat tidak hilang bila akun dihapus.

```mermaid
erDiagram
    pengguna ||--o{ lokasi : "dibuat_oleh (SET NULL)"
    lokasi ||--o{ kelompok_rentan : "CASCADE"
    lokasi ||--o{ kegiatan : "CASCADE"
    lokasi ||--o{ pembacaan_cuaca : "CASCADE"
    lokasi ||--o{ penilaian_risiko : "CASCADE"
    kegiatan |o--o{ penilaian_risiko : "kegiatan_id (CASCADE)"
    lokasi ||--o{ checklist_aksi : "CASCADE"
    aksi_rekomendasi ||--o{ checklist_aksi : "CASCADE"
    pengguna |o--o{ checklist_aksi : "dicentang_oleh (SET NULL)"
    lokasi ||--o{ insiden : "CASCADE"
    pengguna |o--o{ insiden : "dicatat_oleh (SET NULL)"
    ambang_risiko ||--o{ ambang_wbgt : "level"
    ambang_risiko ||--o{ aksi_rekomendasi : "level"

    pengguna {
        int id PK
        text username UK
        text password_hash "pbkdf2-sha256"
        text nama
        text peran "admin | petugas"
        boolean aktif
    }
    lokasi {
        int id PK
        text nama
        text jenis "sekolah | puskesmas | tempat_kerja | olahraga"
        double lat
        double lon
        int dibuat_oleh FK
    }
    kelompok_rentan {
        int id PK
        int lokasi_id FK
        text kategori "UK bersama lokasi_id"
        int jumlah
    }
    kegiatan {
        int id PK
        int lokasi_id FK
        text nama
        timestamp mulai
        timestamp selesai
        text intensitas
        boolean luar_ruang
        text jenis_olahraga "NULL = kegiatan umum"
        text profil_peserta "terlatih | belum_terlatih"
        text status
    }
    pembacaan_cuaca {
        int id PK
        int lokasi_id FK
        timestamp waktu "UK bersama lokasi_id"
        double suhu_c
        double kelembapan
        double radiasi_langsung
    }
    penilaian_risiko {
        int id PK
        int lokasi_id FK
        int kegiatan_id FK "NULL = penilaian umum"
        timestamp waktu
        text metode "heat_index | wbgt"
        double nilai_c
        smallint level_dasar
        smallint level_efektif
    }
    ambang_risiko {
        smallint level PK "0 sampai 4"
        text nama
        double hi_min_c
        double hi_max_c
        text warna_hex
    }
    ambang_wbgt {
        int id PK
        text profil_peserta "UK bersama level"
        smallint level FK
        double wbgt_min_c
        double wbgt_max_c
        text aksi_singkat
    }
    kota_referensi {
        int id PK
        text nama UK
        text provinsi
        double lat
        double lon
    }
    aksi_rekomendasi {
        int id PK
        text jenis_lokasi
        smallint level FK
        int urutan
        text teks
        text sumber
    }
    checklist_aksi {
        int id PK
        int lokasi_id FK
        date tanggal
        int aksi_id FK
        boolean selesai
        int dicentang_oleh FK
    }
    insiden {
        int id PK
        int lokasi_id FK
        timestamp waktu
        text kategori
        int jumlah_orang
        text tindakan
        int dicatat_oleh FK
    }
```

---

## 3. Halaman dan alur

Aplikasi punya 2 dialog dan 7 halaman. Setelah **Dialog Masuk (D1)** berhasil, jendela utama menampilkan sidebar sesuai peran (`Pengguna.MenuTersedia()`).

| ID | Halaman / dialog | Isi singkat | Admin | Petugas |
|---|---|---|---|---|
| D1 | Dialog Masuk | Login; akun nonaktif ditolak; tautan ke pengaturan koneksi | ya | ya |
| D2 | Dialog Pengaturan | Koneksi PostgreSQL + Uji koneksi, mode data contoh/offline, tab Pengguna (kelola akun) | semua tab | tanpa tab Pengguna |
| H1 | Dashboard | Kondisi saat ini, grafik heat index 7 hari, jam berbahaya, kegiatan bentrok | ya | ya |
| H2 | Lokasi Saya | CRUD lokasi dan kelompok rentan, cari nama → koordinat | ubah/hapus | hanya lihat |
| H3 | Jadwal Kegiatan | CRUD kegiatan, cek bentrok, Sarankan jam aman | ya | ya |
| H4 | Aksi & Insiden | Checklist harian dan catatan insiden | ya | ya |
| H5 | Jelajah Kota | Peringkat risiko 12 kota, klik dua kali untuk menambah lokasi | ya | ya |
| H6 | Laporan | Ringkasan bulanan per lokasi dan Ekspor PDF | ya | **tidak ada** |
| H7 | Tentang | Metodologi, ambang, atribusi, disclaimer | ya | ya |

Alur utama: **tambah lokasi (H2) → lihat risiko (H1) → jadwalkan kegiatan (H3) → dapat saran jam aman → isi checklist dan catat insiden (H4) → laporan bulanan (H6)**. Admin melihat 7 menu; Petugas 6 menu (tanpa Laporan). Kelola pengguna ada di D2 dan hanya untuk Admin. Sumber: [`docs/kontrak-domain.md`](docs/kontrak-domain.md) dan [`docs/desain-ui.md`](docs/desain-ui.md).

---

## 4. Struktur folder

```
SiagaPanas.slnx
src/
  SiagaPanas.Core/    logika domain tanpa akses DB (net10.0)
    Model/ Kalkulasi/ Penilaian/ Cuaca/ Geocoding/ Layanan/ Keamanan/ Kontrak/
  SiagaPanas.Data/    repositori PostgreSQL via Npgsql (net10.0)
    Postgres/
  SiagaPanas.App/     aplikasi desktop WinForms (net10.0-windows)
    Ui/ (Halaman/, Dialog/, Kontrol/, Tema.cs)   appsettings.example.json
  SiagaPanas.Api/     Web API read-only, ASP.NET Core Minimal API (net10.0)
tests/
  SiagaPanas.Tests/   xUnit: Core, Data (integrasi), Api
database/             setup.sql, functions.sql, seed.sql, tests/uji_db.sql, alat/
paket/                buat-paket.sh / .ps1, Jalankan-*.bat, Siapkan-Database.bat
alat/                 siapkan-db.sh
docs/                 rancangan/, riset/, kontrak-domain.md, desain-ui.md, uji-blackbox.md
docker-compose.yml    PostgreSQL 17 untuk pengembangan di Mac/Linux
PANDUAN_PENGGUNAAN.md panduan pengguna
```

---

## 5. Cara menjalankan dan membangun

**Prasyarat:** [.NET 10 SDK](https://dotnet.microsoft.com/download), PostgreSQL 17 (lokal atau lewat Docker; lihat bagian 6). Aplikasi desktop hanya berjalan di Windows.

```bash
dotnet build SiagaPanas.slnx
dotnet test SiagaPanas.slnx
```

Di macOS/Linux, build project App memerlukan `-p:EnableWindowsTargeting=true` (hanya untuk kompilasi, App tidak bisa dijalankan di sana).

**Menjalankan aplikasi desktop (Windows):**

```bash
dotnet run --project src/SiagaPanas.App
```

**Menjalankan Web API** (default `http://localhost:5080`):

```bash
dotnet run --project src/SiagaPanas.Api
```

**Membuat paket `.exe` (`dist/SiagaPanas-1.0.zip`):** publish App dan Api sebagai single-file `win-x64`, lalu menyalin skrip SQL, panduan, dan `.bat`.

```bash
bash paket/buat-paket.sh                                   # macOS/Linux
powershell -ExecutionPolicy Bypass -File paket\buat-paket.ps1   # Windows
```

Isi paket dan cara memakainya: [`paket/README.md`](paket/README.md) dan [`PANDUAN_PENGGUNAAN.md`](PANDUAN_PENGGUNAAN.md).

---

## 6. Setup database

Skrip ada di [`database/`](database/README.md). **Urutan wajib: `setup.sql` → `functions.sql` → `seed.sql`** (lalu opsional `tests/uji_db.sql`). Peringatan: `setup.sql` menjalankan `DROP SCHEMA public CASCADE`, jadi pakai database khusus `siagapanas`.

**Docker (macOS/Linux):**

```bash
docker compose up -d
bash alat/siapkan-db.sh      # setup -> functions -> seed -> uji; berhenti di galat pertama
```

Container `siagapanas-pg` membuka port **5433**. Kredensial berikut hanya untuk database pengembangan lokal yang tercantum di `docker-compose.yml`.

**Windows (psql dari instalasi PostgreSQL):**

```bat
createdb -U postgres siagapanas
cd database
psql -U postgres -d siagapanas -v ON_ERROR_STOP=1 -f setup.sql
psql -U postgres -d siagapanas -v ON_ERROR_STOP=1 -f functions.sql
psql -U postgres -d siagapanas -v ON_ERROR_STOP=1 -f seed.sql
```

Dari paket zip, `Siapkan-Database.bat` melakukan langkah yang sama.

**Connection string.** Dibaca dengan prioritas:

1. variabel lingkungan `SIAGAPANAS_PG_CONNECTION`;
2. `ConnectionStrings:Postgres` di `appsettings.json` di samping `.exe` (App dan API).

Salin `src/SiagaPanas.App/appsettings.example.json` menjadi `appsettings.json` lalu ganti `GANTI_PASSWORD`; berkas `appsettings.json` tidak di-commit. Contoh untuk database Docker:

```bash
export SIAGAPANAS_PG_CONNECTION="Host=localhost;Port=5433;Database=siagapanas;Username=postgres;Password=siagapanas_dev"
```

Jika `appsettings.json` belum ada, App membuka Dialog Pengaturan untuk mengisi dan menguji koneksi. Semua waktu memakai WIB (`Asia/Jakarta`).

---

## 7. Informasi akses demo

Akun berikut dibuat oleh `database/seed.sql` (akun demo, bukan password pribadi):

| Peran | Username | Password |
|---|---|---|
| Admin | `admin` | `SiagaPanas#2026` |
| Petugas | `petugas` | `Petugas#2026` |

Data demo yang ikut di seed: 3 lokasi contoh di Yogyakarta (SD Negeri Kotabaru, Puskesmas Gondokusuman, Stadion Mandala Krida), kegiatan demo (Upacara Bendera, Fun Run 5K, dst.), data cuaca contoh "hari panas", dan 12 kota referensi.

---

## 8. Dokumentasi singkat penggunaan

Langkah lengkap per halaman ada di [`PANDUAN_PENGGUNAAN.md`](PANDUAN_PENGGUNAAN.md).

<!-- screenshot diambil di Windows -->

**Masuk dan pengaturan (D1, D2).** Isi username dan password, lalu Enter. Jika koneksi belum diatur, buka Pengaturan, isi koneksi PostgreSQL, klik Uji koneksi, lalu Simpan.

![D1 Masuk](docs/gambar/d1-masuk.png)
![D2 Pengaturan](docs/gambar/d2-pengaturan.png)

**H1 Dashboard.** Pilih lokasi untuk melihat suhu, kelembapan, heat index, dan level risiko saat ini (disegarkan tiap 10 menit), grafik 7 hari, jam berbahaya hari ini, dan kegiatan yang bentrok. Klik dua kali pada kegiatan bentrok untuk membuka Jadwal.

![H1 Dashboard](docs/gambar/h1-dashboard.png)

**H2 Lokasi Saya.** Cari nama tempat untuk mengisi koordinat, pilih jenis lokasi, isi kelompok rentan, lalu Simpan. Petugas hanya bisa melihat.

![H2 Lokasi Saya](docs/gambar/h2-lokasi-saya.png)

**H3 Jadwal Kegiatan.** Tambah kegiatan (untuk olahraga, isi jenis olahraga dan profil peserta). Sistem menandai bentrok dengan metode yang dipakai (heat index atau WBGT); klik Sarankan jam aman lalu Pindahkan.

![H3 Jadwal Kegiatan](docs/gambar/h3-jadwal.png)

**H4 Aksi & Insiden.** Tab Checklist menampilkan aksi sesuai level hari itu dan jenis lokasi; mencentang menyimpan nama pencentang. Tab Insiden mencatat kejadian (pingsan, dehidrasi, dll.).

![H4 Aksi & Insiden](docs/gambar/h4-aksi-insiden.png)

**H5 Jelajah Kota.** Muat peringkat risiko 7 hari untuk 12 kota; klik dua kali satu kota untuk menambahkannya sebagai lokasi.

![H5 Jelajah Kota](docs/gambar/h5-jelajah-kota.png)

**H6 Laporan (Admin).** Pilih lokasi dan bulan, klik Tampilkan, lalu Ekspor PDF.

![H6 Laporan](docs/gambar/h6-laporan.png)

**H7 Tentang.** Metodologi, tabel ambang, referensi, atribusi Open-Meteo, dan disclaimer.

![H7 Tentang](docs/gambar/h7-tentang.png)

---

## 9. Web API

`SiagaPanas.Api` memberi hasil olahan (level risiko, WBGT, jam aman) tanpa login dan hanya data publik. Dokumen OpenAPI tersedia di `/openapi/v1.json`; contoh request ada di `src/SiagaPanas.Api/SiagaPanas.Api.http`. Aplikasi desktop tidak bergantung pada API.

| Endpoint | Isi |
|---|---|
| `GET /api/kesehatan` | Status, waktu server, versi, status database |
| `GET /api/kota` | 12 kota referensi |
| `GET /api/risiko?lat=&lon=&rentan=&hari=` | Prakiraan per jam: suhu, kelembapan, heat index, level dasar dan efektif |
| `GET /api/wbgt?lat=&lon=&profil=` | WBGT per jam beserta aksi untuk profil `terlatih` / `belum_terlatih` |
| `GET /api/jam-aman?lat=&lon=&mulai=&durasi_jam=&profil=` | Saran jam aman terdekat (`profil` diisi untuk olahraga) |
| `GET /api/jelajah` | Peringkat risiko 12 kota minggu ini |

Input salah dijawab `400` dengan pesan bahasa Indonesia; galat cuaca atau database dijawab `503`.

```bash
curl "http://localhost:5080/api/jam-aman?lat=-7.7956&lon=110.3695&durasi_jam=2&profil=belum_terlatih"
```

---

## 10. Mekanisme demo

**Format responsi: Selasa, 9 Des 2026.** Demo aplikasi berupa **video rekaman** (direkam dengan OBS di laptop Windows, mengikuti skenario di bawah), lalu presentasi PPT dan tanya jawab.

Ringkasan dari §10 [`docs/rancangan/SiagaPanas_Junpro.md`](docs/rancangan/SiagaPanas_Junpro.md).

**Persiapan H-1**
- Jalankan `seed.sql` dari nol.
- Buka Dashboard semua lokasi dan Jelajah Kota sampai 12 kota termuat agar cache cuaca terisi.
- Catat satu skenario hari panas. Jika cuaca saat demo sejuk, aktifkan **data contoh** (mode offline) yang berisi hari berlevel Bahaya.

**Skenario (sekitar 7-10 menit)**
1. Masuk sebagai Admin.
2. Tambah lokasi lewat pencarian nama, isi kelompok rentan.
3. Dashboard: kondisi saat ini, level, grafik 7 hari. Buka Jelajah Kota, klik dua kali satu kota untuk menambahkannya.
4. Jadwalkan upacara pukul 10.00 (bentrok), klik Sarankan jam aman. Jadwalkan fun run 5K pukul 15.00 di lapangan olahraga dengan peserta belum terlatih (WBGT, level tinggi); ubah profil ke terlatih (pukul 15.00 tetap batalkan karena WBGT sore melewati ambang batal kedua profil), lalu Sarankan jam aman: profil terlatih mendapat jendela pagi buta.
5. Masuk sebagai Petugas: isi checklist, catat insiden.
6. Masuk sebagai Admin: laporan bulanan, Ekspor PDF.
7. Cabut internet: aplikasi tetap jalan dengan label "Data terakhir".
8. Buka Tentang, tunjukkan class diagram dan ERD di README.
9. Jalankan `Jalankan-API.bat`, buka `/api/jam-aman?...`, lalu tunjukkan [`docs/uji-blackbox.md`](docs/uji-blackbox.md).

**Rencana cadangan**

| Masalah | Solusi |
|---|---|
| Internet putus | Mode offline (data cache atau data contoh) |
| PostgreSQL tidak jalan saat perekaman | Jalankan ulang skrip `setup.sql`, lalu rekam ulang bagian itu |
| Aplikasi galat | Lihat `data/galat.log`, lalu buka ulang |

---

## 11. Metodologi dan referensi

Isi bagian ini sama dengan halaman Tentang. Setiap angka punya sumber di `docs/riset/`.

**Heat index (kegiatan umum, dashboard).** Rumus sederhana NWS, lalu regresi Rothfusz dengan dua penyesuaian NOAA bila hasilnya mencapai ambang; hasil dikonversi ke °C. Kategori NOAA (°C): Aman < 26,7; Waspada 26,7-32,2; Sangat Waspada 32,2-39,4; Bahaya 39,4-51,7; Bahaya Ekstrem ≥ 51,7. Tidak ditemukan kategori heat index resmi BMKG/Kemenkes, jadi kategori NOAA dipakai. Sumber: [`heat-index-nws.md`](docs/riset/heat-index-nws.md), [`kategori-panas-indonesia.md`](docs/riset/kategori-panas-indonesia.md).

**WBGT (kegiatan olahraga), dipilih per jam.**
- **Jam bermatahari** (radiasi langsung/DNI ≥ 120 W/m², atau radiasi tidak diketahui sebagai pilihan konservatif): sWBGT Biro Meteorologi Australia, `0,567·T + 0,393·e + 3,94` (T suhu udara °C, e tekanan uap hPa). Sumber: [`swbgt-bom.md`](docs/riset/swbgt-bom.md).
- **Jam lain (malam, mendung berat):** WBGT teduh `0,7·Tw + 0,3·T`, turunan ISO 7243 tanpa beban surya dengan suhu bola hitam ≈ suhu udara; Tw dari rumus Stull (2011). Ambang 120 W/m² berasal dari definisi sunshine WMO. Sumber dan contoh hitung: [`wbgt-teduh.md`](docs/riset/wbgt-teduh.md).

**Ambang aksi WBGT.** ACSM Expert Consensus Statement on Exertional Heat Illness (2023), Tabel 7, kategori wilayah 3, dibedakan per profil peserta. Sumber: [`wbgt-acsm-2023.md`](docs/riset/wbgt-acsm-2023.md).

| Level | Belum terlatih (°C) | Terlatih (°C) |
|---|---|---|
| 0 | 0-18,3 | 0-25,6 |
| 1 | 18,4-25,6 | 25,7-27,8 |
| 2 | 25,7-27,8 | 27,9-30,0 |
| 3 | 27,9-30,0 | 30,1-32,2 |
| 4 (batalkan) | ≥ 30,1 | ≥ 32,3 |

**Level efektif.** `min(4, dasar + penyesuaian)`, penyesuaian 1 bila lokasi punya kelompok rentan atau kegiatan luar ruang berintensitas berat, dan hanya berlaku jika level dasar ≥ Waspada. `LokasiOlahraga` tidak menambah level untuk kegiatan olahraga karena ambang WBGT sudah dibedakan per profil. Detail: [`docs/kontrak-domain.md`](docs/kontrak-domain.md).

**Jam aman.** Jendela pertama sepanjang durasi kegiatan dengan semua jam berlevel efektif ≤ Waspada, dalam jam operasional 05.00-21.00, dicari sampai 7 hari ke depan.

**Data cuaca dan atribusi.** Prakiraan dan geocoding dari [Open-Meteo.com](https://open-meteo.com/), lisensi [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), tanpa API key, penggunaan nonkomersial; batas gratis 600/menit, 5.000/jam, 10.000/hari. Sumber: [`lisensi-dan-batas.md`](docs/riset/lisensi-dan-batas.md). Rekomendasi aksi bersumber CDC/OSHA/NIOSH/ACSM/Kemenkes: [`aksi-rekomendasi.md`](docs/riset/aksi-rekomendasi.md). Daftar kota: [`kota-referensi.md`](docs/riset/kota-referensi.md).

**Referensi utama**
- NOAA/NWS WPC, [The Heat Index Equation](https://www.wpc.ncep.noaa.gov/html/heatindex_equation.shtml); NWS, [Heat Index](https://www.weather.gov/safety/heat-index).
- Roberts dkk., ACSM Expert Consensus Statement on Exertional Heat Illness, *Current Sports Medicine Reports* 22(4), 2023, [doi:10.1249/JSR.0000000000001058](https://doi.org/10.1249/JSR.0000000000001058).
- Bureau of Meteorology, [About the WBGT and Apparent Temperature indices](https://www.bom.gov.au/info/thermal_stress/).
- Stull, R. (2011), J. Appl. Meteor. Climatol. 50(11), 2267-2269, doi:10.1175/JAMC-D-11-0143.1.

**Keterbatasan dan disclaimer**
- sWBGT adalah pendekatan dari suhu dan kelembapan; hasilnya cenderung terlalu tinggi saat mendung, berangin, atau matahari rendah. Ia bukan pengganti alat ukur WBGT di lapangan.
- Koefisien Stull dikonfirmasi dari sumber sekunder (situs makalah memblokir akses otomatis), dan Tw psikrometrik dipakai sebagai pengganti suhu bola basah alami tanpa koreksi bias. Ambang keras 120 W/m² menimbulkan lonjakan nilai di batasnya.
- Corrigendum ACSM (DOI 10.1249/JSR.0000000000001048) meralat versi 2021; Tabel 7 berasal dari artikel pengganti 2023. Isi ralat belum dibaca langsung, jadi perubahan pada Tabel 7, jika ada, belum terverifikasi ([`wbgt-acsm-2023.md`](docs/riset/wbgt-acsm-2023.md)).
- Kelompok rentan dan pekerja berat luar ruang diakui lebih berisiko oleh WHO dan CDC. Besaran +1 level adalah keputusan desain konservatif SiagaPanas, sejalan secara kualitatif dengan NWS HeatRisk dan saran NIOSH, tetapi bukan aturan baku ([`kelompok-rentan.md`](docs/riset/kelompok-rentan.md)).
- Koordinat lokasi contoh adalah perkiraan, bukan hasil geocoding resmi per bangunan.
- **SiagaPanas bukan alat medis dan bukan pengganti peringatan resmi BMKG, tenaga kesehatan, atau alat ukur WBGT.** Keputusan keselamatan tetap di tangan penyelenggara.

---

## 12. Pengujian

| Jenis | Isi | Menjalankan |
|---|---|---|
| Unit test Core | Kalkulator heat index (8 titik acuan NWS), WBGT, level, jam aman, PBKDF2, layanan | `dotnet test SiagaPanas.slnx` |
| Test integrasi Data | CRUD semua tabel ke PostgreSQL; dilewati bila `SIAGAPANAS_TES_DB` tidak diatur | `SIAGAPANAS_TES_DB=<connection string> dotnet test` |
| Test API | `WebApplicationFactory`, kasus berhasil dan input salah per endpoint | termasuk `dotnet test` |
| Uji SQL | Constraint, CASCADE, fungsi, trigger dalam transaksi yang di-ROLLBACK | `bash alat/siapkan-db.sh` (cetak `uji_db: SEMUA LULUS`) |
| Uji black-box (format Lab 10.2) | Kasus positif/negatif per halaman, dialog, dan endpoint | [`docs/uji-blackbox.md`](docs/uji-blackbox.md), diisi di Windows |

Hasil terakhir (5 Des 2026): 519 test lulus, 1 dilewati (test jaringan); dengan database Docker semuanya lulus. **UI belum pernah dijalankan; uji di Windows masih menunggu.**

---

## 13. Catatan progres

### Progres (sesuai §9 rancangan)

- [x] Fase 1 Core: model, kalkulator, metode penilaian, perencana, penyedia cuaca, geocoding, cache
- [x] Fase 2 Database: `setup.sql`, `functions.sql`, `seed.sql`, `uji_db.sql` (ERD ada di README ini)
- [x] Fase 3 Data layer dan login PBKDF2
- [x] Fase 3b Web API (6 endpoint, test, `.http`)
- [x] Fase 4 UI kerangka, shell, D1, D2 (ter-build; belum dijalankan)
- [x] Fase 5 halaman inti H1, H2, H3, H7 (ter-build; belum dijalankan)
- [x] Fase 6 halaman pelengkap H4, H5, H6, kelola pengguna (ter-build; belum dijalankan)
- [x] Fase 7 (sebagian): mode offline, log galat, skrip `paket/`
- [ ] Fase 7 (sisa): uji black-box di Windows, uji offline dan instalasi bersih dari zip, GitHub Release v1.0
- [ ] Fase 8: screenshot tiap halaman, Pages aktif
- [ ] Fase 9: skrip demo, video demo, slide, latihan pertanyaan

Bukti MVP Modul 10 ada di repo ini: GitHub Release v1.0 (zip paket), [`PANDUAN_PENGGUNAAN.md`](PANDUAN_PENGGUNAAN.md), dan tabel uji black-box [`docs/uji-blackbox.md`](docs/uji-blackbox.md).

