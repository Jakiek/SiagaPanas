# Desain UI SiagaPanas (WinForms)

Sumber kebenaran untuk tampilan dan perilaku UI. UI ditulis **tanpa Designer** (kode saja, seperti SunSaver), di-build di Mac, dan dijalankan di Windows. Karena tata letak tidak bisa dilihat saat menulis, semua halaman memakai pola tata letak yang sama dan aman di bawah ini.

## Aturan tata letak (wajib)

- Tata letak memakai `TableLayoutPanel` / `FlowLayoutPanel` dengan `Dock`, `AutoSize`, dan ukuran kolom/baris persen atau `AutoSize`. Hindari `Location`/`Size` absolut kecuali di dalam kontrol kustom kecil.
- Form utama minimal 1100×720, `AutoScaleMode = Dpi`. Setiap halaman tetap terbaca di 1366×768 dengan skala 125%.
- Satu font: `Segoe UI` 10 pt (judul halaman 16 pt bold, judul kartu 11 pt bold). Akses font hanya lewat `Tema`.
- Teks UI berbahasa Indonesia. Tanggal dan angka memakai `CultureInfo("id-ID")`.
- Semua operasi I/O (DB, HTTP) berjalan `async` dan tidak memblokir UI. Tombol dinonaktifkan selama proses, dan kursor `WaitCursor` ditampilkan.
- Setiap handler event dibungkus `HalamanBasis.JalankanAmanAsync(...)`. Galat ditampilkan lewat snackbar/MessageBox ramah dan ditulis ke `data/galat.log` (`PencatatGalat`).

## Tema (`Ui/Tema.cs`)

| Token | Nilai |
|---|---|
| Latar aplikasi | `#F5F6F8` |
| Kartu | `#FFFFFF`, border `#E0E3E7` |
| Sidebar | `#1F2A37`, teks `#E5E7EB`, item aktif `#F97316` (oranye panas) |
| Aksen utama (tombol primer) | `#EA580C` |
| Teks utama / sekunder | `#111827` / `#6B7280` |
| Level 0 Aman | `#2E7D32` |
| Level 1 Waspada | `#F9A825` |
| Level 2 Sangat Waspada | `#EF6C00` |
| Level 3 Bahaya | `#C62828` |
| Level 4 Bahaya Ekstrem | `#6A1B9A` |

`Tema.WarnaLevel(LevelRisiko)`, `Tema.NamaLevel(LevelRisiko)` ("Aman", "Waspada", "Sangat Waspada", "Bahaya", "Bahaya Ekstrem"), dan `Tema.TeksKontras(Color)` (putih/hitam untuk teks di atas warna level).

## Kerangka

- `Program.Main`:
  1. Muat konfigurasi.
  2. Jika koneksi DB belum diisi atau gagal, buka **Dialog Pengaturan**.
  3. Buka **Dialog Masuk**.
  4. Jika berhasil, buka `FormUtama`.
  5. Keluar dari FormUtama kembali ke Dialog Masuk (loop sampai pengguna menutup Dialog Masuk).
- `KonteksAplikasi` (satu objek, dibuat di Program) memegang: konfigurasi, semua repositori (Data), layanan Core (`LayananRisiko`, `LayananJelajah`, `LayananAkun`), penyedia cuaca (dengan cache), geocoder, `Pengguna PenggunaAktif`, dan flag `PakaiDataContoh`. Halaman menerima `KonteksAplikasi` lewat konstruktor.
- `FormUtama`:
  - **Kiri:** sidebar lebar 220 berisi logo teks "SiagaPanas" dan tombol menu dari `PenggunaAktif.MenuTersedia()`.
  - **Atas:** header berisi judul halaman aktif, nama + peran pengguna, label mode ("Data contoh" berwarna oranye jika aktif), tombol **Pengaturan**, dan tombol **Keluar**.
  - **Tengah:** panel konten yang menampung satu `HalamanBasis`.
  - **Pindah halaman:** jika halaman aktif `PunyaPerubahanBelumDisimpan`, tanyakan konfirmasi dulu. Halaman dibuat sekali lalu di-cache; `MuatAsync()` dipanggil setiap kali halaman ditampilkan.
- `HalamanBasis : UserControl` (abstract): `abstract string Judul`, `abstract Task MuatAsync()`, `virtual bool PunyaPerubahanBelumDisimpan => false`, `protected Task JalankanAmanAsync(Func<Task> aksi, string pesanGagal)`, `protected void TampilkanInfo/Peringatan(string)` (snackbar).
- `DialogBasis : Form` (abstract): tombol OK/Batal standar, `AcceptButton`/`CancelButton`, ukuran tetap, posisi tengah induk, `abstract bool Validasi()` dipanggil sebelum menutup dengan OK.
- Kontrol kustom (`Ui/Kontrol/`):
  - `Kartu`: panel putih ber-border dengan judul dan isi.
  - `LencanaLevel`: label berwarna level.
  - `KartuKondisi`: kartu kondisi saat ini.
  - `Snackbar`: pesan bawah yang hilang setelah 4 detik.
  - `TombolPrimer` / `TombolSekunder`.
  - `PemilihLokasi`: ComboBox lokasi dengan event `LokasiBerubah`.

## Halaman dan dialog

| ID | Nama | Isi wajib |
|---|---|---|
| D1 | Dialog Masuk | Username, password (masked), tombol Masuk, tautan "Pengaturan koneksi…", pesan galat di bawah form (bukan MessageBox), Enter = Masuk. Login lewat `LayananAkun`. Akun nonaktif ditolak. |
| D2 | Dialog Pengaturan | Tab **Koneksi**: host, port, database, user, password, tombol *Uji koneksi* (hasil berwarna), simpan ke `appsettings.json` di samping exe. Tab **Mode**: centang "Gunakan data contoh (mode demo/offline)". Tab **Pengguna** (hanya Admin): grid pengguna; tambah, ubah nama/peran, nonaktifkan, dan reset password (validasi `PasswordHasher.ValidasiPassword`). |
| H1 | Dashboard | `PemilihLokasi`. `KartuKondisi` (suhu, RH, heat index, level, waktu data, label "Data terakhir: …" jika dari cache). Timer 10 menit untuk kondisi saat ini. Grafik ScottPlot heat index per jam 7 hari dengan pita warna level di latar. Daftar "Jam berbahaya hari ini". Daftar "Kegiatan bentrok 7 hari ke depan" (klik → buka Jadwal). Tombol Segarkan. |
| H2 | Lokasi Saya | Kiri: daftar lokasi (grid: nama, jenis). Kanan: form nama, jenis (Sekolah / Puskesmas / Tempat Kerja / Lapangan-Rute Olahraga), alamat, kotak cari nama tempat + tombol Cari (geocoding → daftar hasil, klik untuk mengisi lat/lon), lat/lon (`NumericUpDown`, 6 desimal), tabel kelompok rentan (5 kategori × jumlah). Tombol Baru / Simpan / Hapus (dengan konfirmasi). Validasi di form. Peringatan perubahan belum disimpan. Petugas hanya bisa melihat (kontrol read-only). |
| H3 | Jadwal Kegiatan | `PemilihLokasi`. Grid kegiatan 7 hari ke depan (nama, waktu, status, metode, level tertinggi berwarna). Form: nama, tanggal, jam mulai, durasi (jam), intensitas, luar ruang, centang "Kegiatan olahraga" → jenis olahraga, profil peserta, jumlah peserta. Simpan → cek bentrok otomatis. Panel hasil: metode (Heat index / WBGT), level tertinggi, aksi singkat (WBGT), daftar jam bermasalah. Tombol **Sarankan jam aman** → tampilkan saran; tombol "Pindahkan ke jam ini" mengubah waktu dan status `dipindah`; jika tidak ada jam aman, tampilkan "Pindahkan ke dalam ruang". Tombol Batalkan kegiatan (status `dibatalkan`). Implementasi: metode ditampilkan di kolom Risiko bersama level, bukan kolom terpisah. |
| H4 | Aksi & Insiden | `TabControl`. **Checklist Harian**: lokasi, tanggal, level hari itu (dari penilaian), `CheckedListBox`/grid berisi aksi (teks + sumber sebagai tooltip); mencentang langsung tersimpan dengan nama pencentang. **Insiden**: grid insiden 30 hari terakhir dan form catat insiden (waktu, kategori, jumlah orang, tindakan). |
| H5 | Jelajah Kota | Tombol Muat (1 request multi-koordinat). Grid peringkat 12 kota (peringkat, kota, provinsi, heat index maks 7 hari, level maks berwarna, hari terpanas). Grafik batang ScottPlot heat index maks per kota. Klik dua kali → dialog kecil memilih jenis lokasi → simpan sebagai lokasi baru. |
| H6 | Laporan | Pemilih lokasi, bulan, dan tahun. Ringkasan: hari per level (grafik batang berwarna level), jumlah insiden, orang terdampak, kegiatan dipindah/dibatalkan. Tabel insiden bulan itu. Tombol **Ekspor PDF** (QuestPDF, `SaveFileDialog`), berisi judul, lokasi, periode, ringkasan, tabel, catatan metodologi, dan tanggal cetak. |
| H7 | Tentang | Teks metodologi heat index (rumus, tabel ambang berwarna), WBGT (rumus sWBGT, keterbatasan, tabel ambang per profil), aturan level efektif, sumber data (Open-Meteo, CC BY 4.0, atribusi wajib), referensi, disclaimer ("bukan pengganti peringatan resmi BMKG atau alat ukur WBGT"), versi aplikasi. |

## Perilaku data contoh / offline

- Jika request cuaca gagal, pakai data terakhir dengan label "Data terakhir: <waktu>". Implementasi (5 Des 2026): cadangan dibaca dari cache berkas, bukan dari `pembacaan_cuaca` (tabel itu riwayat untuk laporan).
- Jika data contoh aktif, penyedia cuaca diganti `DataContohCuaca` (hari panas deterministik), dan semua halaman menampilkan lencana "Data contoh".
