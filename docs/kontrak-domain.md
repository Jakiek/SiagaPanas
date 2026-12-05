# Kontrak domain SiagaPanas

Sumber kebenaran tunggal untuk nilai yang dipakai bersama oleh Core (C#), database (SQL), Data layer, Web API, dan UI. Jika salah satu berubah, ubah di sini dulu.

## Nilai enum (C# ↔ kolom teks PostgreSQL)

| Enum C# (`SiagaPanas.Core.Model`) | Nilai C# → nilai DB |
|---|---|
| `Peran` | `Admin` → `admin`, `Petugas` → `petugas` |
| `JenisLokasi` | `Sekolah` → `sekolah`, `Puskesmas` → `puskesmas`, `TempatKerja` → `tempat_kerja`, `Olahraga` → `olahraga` |
| `KategoriRentan` | `Anak` → `anak`, `Lansia` → `lansia`, `IbuHamil` → `ibu_hamil`, `PenyakitKronis` → `penyakit_kronis`, `PekerjaLapangan` → `pekerja_lapangan` |
| `Intensitas` | `Ringan` → `ringan`, `Sedang` → `sedang`, `Berat` → `berat` |
| `JenisOlahraga` | `Lari` → `lari`, `SepakBola` → `sepak_bola`, `Bersepeda` → `bersepeda`, `Hiking` → `hiking`, `Lainnya` → `lainnya` |
| `ProfilPeserta` | `Terlatih` → `terlatih`, `BelumTerlatih` → `belum_terlatih` |
| `StatusKegiatan` | `Terjadwal` → `terjadwal`, `Dipindah` → `dipindah`, `Dibatalkan` → `dibatalkan`, `Selesai` → `selesai` |
| `KategoriInsiden` | `Pingsan` → `pingsan`, `Dehidrasi` → `dehidrasi`, `KramPanas` → `kram_panas`, `KelelahanPanas` → `kelelahan_panas`, `HeatStroke` → `heat_stroke`, `Lainnya` → `lainnya` |
| `JenisMetode` | `HeatIndex` → `heat_index`, `Wbgt` → `wbgt` |
| `LevelRisiko` | `Aman` = 0, `Waspada` = 1, `SangatWaspada` = 2, `Bahaya` = 3, `BahayaEkstrem` = 4 (disimpan sebagai `smallint`) |

Konversi dilakukan di satu tempat: `SiagaPanas.Core.Model.KodeDb` (`KeDb(enum)` dan `DariDb<TEnum>(string)`).

## Aturan risiko

- **Heat index (kegiatan umum dan dashboard):** level dasar menurut kategori NOAA (°C): Aman < 26,7; Waspada 26,7–32,2; Sangat Waspada 32,2–39,4; Bahaya 39,4–51,7; Bahaya Ekstrem ≥ 51,7. Batas bawah inklusif.
- **WBGT (kegiatan dengan `JenisOlahraga` terisi):** level dan aksi dari tabel `ambang_wbgt` per `ProfilPeserta`. Profil kosong diperlakukan sebagai `BelumTerlatih` (konservatif).
  - Rumus per jam (perubahan 5 Des 2026, `KalkulatorWbgt.HitungC(t, rh, dni)`): jika DNI ≥ 120 W/m² atau radiasi tidak diketahui, pakai sWBGT BoM; jika tidak, pakai WBGT teduh `0,7·Tw(Stull 2011) + 0,3·T`. Sumber: `docs/riset/wbgt-teduh.md`.
  - Sumbernya ACSM 2023 Tabel 7, Kategori wilayah 3 (`docs/riset/wbgt-acsm-2023.md`). Setiap profil punya 5 pita (level 0–4) dengan batas **tercetak** di resolusi 0,1 °C: `wbgt_min_c` dan `wbgt_max_c` inklusif. Pita pertama mulai di 0, pita terakhir `max = NULL`.
  - Pencarian: WBGT dibulatkan ke 1 desimal (`MidpointRounding.AwayFromZero`), lalu dicari pita dengan `min ≤ v ≤ max`. Pita harus bersambung: `min` berikutnya = `max` sebelumnya + 0,1.
  - Belum terlatih: 0–18,3 / 18,4–25,6 / 25,7–27,8 / 27,9–30,0 / ≥ 30,1 (batalkan). Terlatih: 0–25,6 / 25,7–27,8 / 27,9–30,0 / 30,1–32,2 / ≥ 32,3 (batalkan).
- **Level efektif:** `min(4, dasar + Lokasi.PenyesuaianLevel(kegiatan))`, dan penyesuaian hanya berlaku jika dasar ≥ Waspada. Penyesuaian dasar = 1 jika lokasi punya kelompok rentan (jumlah > 0), atau kegiatan luar ruang berintensitas berat. `LokasiOlahraga` tidak menambah level untuk kegiatan olahraga, karena ambang WBGT sudah dibedakan per profil peserta (menghindari hitung ganda).
- **Bentrok:** kegiatan luar ruang dengan setidaknya satu jam di `[Mulai, Selesai)` berlevel efektif ≥ Sangat Waspada.
- **Jam aman:** jendela pertama sepanjang durasi kegiatan (dibulatkan ke atas per jam), dengan semua jamnya berlevel efektif ≤ Waspada, dalam jam operasional 05.00–21.00, dicari mulai waktu yang diminta sampai 7 hari ke depan.

## Password

- PBKDF2-HMAC-SHA256, 100.000 iterasi, salt acak 16 byte, hash 32 byte.
- Format string yang disimpan di `pengguna.password_hash`: `pbkdf2-sha256$100000$<salt base64>$<hash base64>`.
- Verifikasi dengan perbandingan waktu-konstan (`CryptographicOperations.FixedTimeEquals`).
- Implementasi tunggal: `SiagaPanas.Core.Keamanan.PasswordHasher`. Skrip seed membuat hash dengan algoritma yang sama.

## Akun demo (dari `database/seed.sql`, bukan password pribadi)

| Peran | Username | Password |
|---|---|---|
| Admin | `admin` | `SiagaPanas#2026` |
| Petugas | `petugas` | `Petugas#2026` |

## Menu per peran (`Pengguna.MenuTersedia()`)

| Halaman (`HalamanId`) | Admin | Petugas |
|---|---|---|
| `Dashboard` (H1) | ✅ | ✅ |
| `LokasiSaya` (H2) | ✅ | ✅ (lihat saja) |
| `JadwalKegiatan` (H3) | ✅ | ✅ |
| `AksiInsiden` (H4) | ✅ | ✅ |
| `JelajahKota` (H5) | ✅ | ✅ |
| `Laporan` (H6) | ✅ | ❌ |
| `Tentang` (H7) | ✅ | ✅ |

Kelola pengguna (di Dialog Pengaturan) dan ubah/hapus lokasi hanya untuk Admin (`BolehMengelolaPengguna()`, `BolehMengubahLokasi()`).

## Konfigurasi

- Connection string: env `SIAGAPANAS_PG_CONNECTION` jika ada; jika tidak, `ConnectionStrings:Postgres` di `appsettings.json` di samping `.exe`/API.
- Zona waktu: semua waktu lokal `Asia/Jakarta` (WIB), disimpan sebagai `timestamp without time zone` berisi waktu WIB, sesuai keluaran Open-Meteo dengan `timezone=Asia/Jakarta`.
