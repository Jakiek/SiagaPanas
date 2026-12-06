# Panduan Penggunaan SiagaPanas

SiagaPanas membantu penyelenggara memantau risiko panas, menjadwalkan kegiatan, dan mencatat tindakan serta insiden. Panduan ini untuk Tugas Kelompok MVP Modul 10.

## 1. Instalasi (±2 menit setelah PostgreSQL terpasang)

**Persyaratan:** Windows 10 atau 11 64-bit (x64). Paket sudah menyertakan .NET.

1. Ekstrak `SiagaPanas-1.0.zip`, lalu buka folder hasil ekstraksi.
2. Pasang PostgreSQL 17 atau 18 beserta alat baris perintahnya. Simpan password yang dibuat saat instalasi. [Unduh PostgreSQL untuk Windows](https://www.postgresql.org/download/windows/).
3. Jalankan `Siapkan-Database.bat`. Tekan Enter untuk memakai user `postgres`, masukkan password PostgreSQL, lalu tunggu pesan **BERHASIL**. Skrip membuat database `siagapanas` dan menjalankan `setup.sql`, `functions.sql`, lalu `seed.sql`. Jika database itu sudah ada, skrip menghapus dan membuat ulang isi skema `public`, termasuk data yang sudah dicatat.
4. Jalankan `Jalankan-SiagaPanas.bat`. Pada peluncuran pertama, skrip membuat `app\appsettings.json`, membuka berkas itu di Notepad, dan berhenti sementara. Ganti `GANTI_PASSWORD` dengan password PostgreSQL, simpan berkas, lalu tekan tombol apa saja untuk membuka aplikasi. Selama `GANTI_PASSWORD` belum diganti, skrip tidak menjalankan aplikasi.

## 2. Konfigurasi database

Buka **Pengaturan koneksi…** dari dialog masuk atau **Pengaturan** dari jendela utama. Di tab **Koneksi**, isi host (`localhost`), port (`5432`), database (`siagapanas`), user (`postgres`), dan password PostgreSQL. Sesuaikan nilai dengan instalasi Anda. Klik **Uji koneksi**, lalu **Simpan** setelah uji berhasil. Aplikasi membuat atau memperbarui `appsettings.json` di samping `SiagaPanas.exe`. Jika koneksi diubah setelah masuk, tutup dan buka kembali aplikasi.

Sebagai alternatif, jalankan perintah ini di PowerShell sebelum membuka aplikasi atau API dari jendela yang sama. Variabel `SIAGAPANAS_PG_CONNECTION` diutamakan atas isi berkas.

```powershell
$env:SIAGAPANAS_PG_CONNECTION = 'Host=localhost;Port=5432;Database=siagapanas;Username=postgres;Password=GANTI_PASSWORD'
```

Ganti `GANTI_PASSWORD` sebelum menjalankan aplikasi.

| Peran | Username | Password demo |
|---|---|---|
| Admin | `admin` | `SiagaPanas#2026` |
| Petugas | `petugas` | `Petugas#2026` |

## 3. Cara memakai aplikasi

Admin dapat membuka ketujuh halaman dan mengelola pengguna. Petugas dapat membuka **Dashboard**, **Lokasi Saya** (lihat saja), **Jadwal Kegiatan**, **Aksi & Insiden**, **Jelajah Kota**, dan **Tentang**. Gunakan **Keluar** untuk kembali ke dialog masuk dan berganti akun. Jadwal dan prakiraan memakai WIB.

### D1. Dialog Masuk

1. Isi **Username** dan **Password**, lalu klik **Masuk** atau tekan Enter.
2. Jika muncul pesan galat, cocokkan username dan password dengan tabel akun demo. Untuk memperbaiki koneksi, buka **Pengaturan koneksi…**.

### D2. Dialog Pengaturan

1. Buka tab **Koneksi** untuk menguji dan menyimpan pengaturan database seperti pada bagian 2.
2. Di tab **Mode**, centang **Gunakan data contoh (mode demo/offline)** dan klik **Simpan**. Label **Data contoh** muncul di bagian atas. Mode ini memakai cuaca simulasi tanpa internet dan tetap memerlukan PostgreSQL untuk login dan penyimpanan. Hapus centang dan simpan untuk kembali ke cuaca langsung.
3. Sebagai Admin, buka tab **Pengguna** untuk menambah akun. Pilih akun yang ada untuk mengubah nama atau peran, mengaktifkan atau menonaktifkan akun, atau mereset password.

### H1. Dashboard

1. Pilih lokasi untuk melihat suhu, kelembapan, heat index, level risiko, serta waktu data. Kondisi saat ini disegarkan setiap 10 menit. Klik **Segarkan** untuk memperbarui secara manual.
2. Lihat grafik heat index 7 hari dan daftar **Jam berbahaya hari ini**. Klik dua kali baris kegiatan bentrok untuk membuka **Jadwal Kegiatan**.

### H2. Lokasi Saya

1. Sebagai Admin, klik **Baru** atau pilih lokasi dari daftar untuk menyuntingnya. Isi nama, jenis, dan alamat.
2. Masukkan koordinat atau cari nama tempat dengan **Cari** dan pilih hasil untuk mengisi lintang dan bujur. Isi jumlah orang pada kategori kelompok rentan yang sesuai.
3. Klik **Simpan**. Untuk menghapus lokasi, pilih barisnya, klik **Hapus**, lalu konfirmasi. Petugas dapat memilih lokasi untuk melihat rinciannya.

### H3. Jadwal Kegiatan

1. Pilih lokasi dan klik **Baru**. Isi nama, tanggal, jam mulai, durasi, intensitas, serta apakah kegiatan di luar ruang. Untuk olahraga, centang **Kegiatan olahraga** dan isi jenis olahraga, profil, serta jumlah peserta.
2. Klik **Simpan & cek**. Lihat metode penilaian, level tertinggi, jam yang bermasalah, dan aksi untuk olahraga pada panel hasil. Untuk membatalkan acara, pilih barisnya, klik **Batalkan kegiatan**, lalu konfirmasi.
3. Untuk demo, aktifkan **Data contoh**. Pilih **SD Negeri Kotabaru (contoh)** dan buka **Upacara Bendera** luar ruang pukul **10.00**, atau buat ulang untuk tanggal besok. Biarkan centang olahraga kosong agar penilaian memakai heat index. Lihat bentroknya dan coba **Sarankan jam aman**.
4. Pilih **Stadion Mandala Krida** dan buka atau buat **Fun Run 5K Yogyakarta** luar ruang pukul **15.00** selama dua jam, dengan jenis **Lari** dan profil **Belum terlatih**. Lihat level dan aksi WBGT di panel hasil. Ubah profil menjadi **Terlatih**, lalu klik **Simpan & cek**. Pada data contoh, kedua profil bisa tetap berlevel **Bahaya Ekstrem** pukul 15.00 karena WBGT melampaui kedua ambang pembatalan.
5. Klik **Sarankan jam aman** untuk profil **Terlatih**. Pada data contoh, jendela dua jam mulai pukul **05.00** dapat memenuhi ambang profil terlatih. Jika tombol **Pindahkan ke jam ini** muncul, klik untuk menyimpan waktu baru dan status **Dipindah**. Jika tidak ada jendela aman dalam tujuh hari, aplikasi menyarankan memindahkan kegiatan ke dalam ruang.

### H4. Aksi & Insiden

1. Di **Checklist Harian**, pilih lokasi dan tanggal. Lihat level dan daftar aksi, lalu centang aksi yang sudah dilakukan. Centang tersimpan bersama nama pengguna.
2. Di tab **Insiden**, pilih lokasi dan lihat riwayat 30 hari terakhir. Klik **Baru**, isi waktu, kategori, jumlah orang terdampak, dan tindakan, lalu klik **Simpan**.

### H5. Jelajah Kota

1. Klik **Muat peringkat** untuk melihat tabel dan grafik risiko panas 7 hari di 12 kota.
2. Sebagai Admin, klik dua kali baris kota, pilih jenis lokasi, periksa namanya, lalu klik **Simpan**.

### H6. Laporan

1. Sebagai Admin, pilih lokasi, bulan, dan tahun, lalu klik **Tampilkan**. Lihat jumlah hari per level, tabel insiden, total orang terdampak, dan kegiatan yang dipindah atau dibatalkan.
2. Klik **Ekspor PDF**, pilih nama serta folder tujuan, lalu simpan.

### H7. Tentang

1. Buka **Tentang** untuk melihat versi aplikasi, rumus heat index dan WBGT (sWBGT saat bermatahari, WBGT teduh saat tidak), ambang risiko per profil, aturan penyesuaian level, serta sumber dan referensi.
2. Perhatikan batasan penilaian aplikasi. Untuk keputusan lapangan, rujuk peringatan resmi BMKG dan pengukuran WBGT setempat.

## 4. Web API

1. Jalankan `Jalankan-API.bat`. Jika `api\appsettings.json` masih berisi `GANTI_PASSWORD`, skrip membuka berkas itu di Notepad. Ganti dengan password PostgreSQL, simpan berkas, lalu tekan tombol apa saja.
2. API berjalan di `http://localhost:5080`. Buka `/api/kesehatan` di browser untuk melihat status server. [Cek status API](http://localhost:5080/api/kesehatan).
3. Jalankan contoh berikut dari terminal Windows. Contoh yang memerlukan koordinat memakai Yogyakarta. Permintaan jam aman memakai waktu WIB saat ini. Tambahkan `&mulai=YYYY-MM-DDTHH:mm` ke URL jika ingin menentukan tanggal dan jam mulai.

```powershell
curl.exe "http://localhost:5080/api/kesehatan"
curl.exe "http://localhost:5080/api/kota"
curl.exe "http://localhost:5080/api/risiko?lat=-7.7956&lon=110.3695&rentan=false&hari=7"
curl.exe "http://localhost:5080/api/wbgt?lat=-7.7956&lon=110.3695&profil=belum_terlatih&hari=7"
curl.exe "http://localhost:5080/api/jam-aman?lat=-7.7956&lon=110.3695&durasi_jam=2&profil=terlatih"
curl.exe "http://localhost:5080/api/jelajah"
```

| Endpoint | Keluaran |
|---|---|
| `GET /api/kesehatan` | Status server, waktu WIB, versi, dan status database. |
| `GET /api/kota` | Daftar 12 kota referensi dan koordinatnya. |
| `GET /api/risiko` | Prakiraan heat index dan level risiko per jam. `rentan` menerima `true` atau `false`. |
| `GET /api/wbgt` | Prakiraan WBGT dan aksi per jam. `profil` menerima `terlatih` atau `belum_terlatih` (nilai bawaan). |
| `GET /api/jam-aman` | Saran jam aman terdekat atau pesan jika tidak ditemukan. Durasi 1–12 jam. Isi `profil` untuk penilaian olahraga. |
| `GET /api/jelajah` | Peringkat risiko panas 7 hari untuk 12 kota. |

**Kode status.** `200` berarti permintaan berhasil. `400` berarti masukan salah, dengan pesan seperti `{"galat":"Parameter 'lat' wajib diisi."}`. `503` berarti data cuaca atau referensi yang diperlukan sedang tidak tersedia.

`/api/kota` dan `/api/jelajah` memakai data kota dari PostgreSQL. API memiliki konfigurasi dan cache cuaca sendiri. Aplikasi desktop dapat dipakai tanpa menjalankan API.

## 5. Masalah umum

| Masalah | Langkah |
|---|---|
| Koneksi database gagal | Periksa layanan PostgreSQL, isian tab **Koneksi**, dan variabel `SIAGAPANAS_PG_CONNECTION` jika dipakai. Jalankan **Uji koneksi** kembali. |
| `psql` tidak ditemukan | Pasang alat baris perintah PostgreSQL. Tambahkan folder `bin` PostgreSQL ke `PATH` jika terpasang di lokasi lain, lalu jalankan kembali skrip. Contoh folder bawaan `C:\Program Files\PostgreSQL\17\bin`. |
| Internet terputus | Jika cache tersedia, Dashboard menampilkan **Data terakhir** beserta waktunya. Jika belum ada cache, aktifkan mode **Data contoh** untuk demo. |
| Aplikasi menampilkan galat | Buka `data\galat.log` di samping program, yaitu `app\data\galat.log` untuk aplikasi desktop atau `api\data\galat.log` untuk API. |
| Windows menampilkan SmartScreen | Jika paket berasal dari rilis SiagaPanas yang Anda kenal, pilih **More info → Run anyway** [cek di Windows]. |

## 6. Membangun dari sumber

Pasang .NET SDK 10 dan jalankan dari root proyek. Pada macOS, tambahkan `-p:EnableWindowsTargeting=true` pada `dotnet test` untuk menargetkan proyek WinForms di solution.

```bash
dotnet test
dotnet run --project src/SiagaPanas.Api
```

Buat `dist/SiagaPanas-1.0.zip` dengan salah satu perintah berikut.

- Di macOS, jalankan `bash paket/buat-paket.sh`.
- Di Windows, jalankan `powershell -ExecutionPolicy Bypass -File paket\buat-paket.ps1`.
