# Database SiagaPanas (PostgreSQL 17)

Skema, fungsi, data awal, dan uji untuk SiagaPanas. Sumber kebenaran: `docs/rancangan/SiagaPanas_Junpro.md` §5 dan `docs/kontrak-domain.md`.

| Berkas | Isi |
|---|---|
| `setup.sql` | **Menghapus schema `public`** lalu membuat 12 tabel, constraint, index, trigger `diperbarui_pada` |
| `functions.sql` | Fungsi `st_*` (CRUD dan query, satu-satunya pintu masuk dari C#) serta `fn_ringkasan_bulanan`, `fn_jam_berbahaya` |
| `seed.sql` | Referensi (ambang, aksi, kota), akun demo, 3 lokasi, kegiatan, cuaca contoh "hari panas", insiden dan checklist contoh |
| `tests/uji_db.sql` | Uji constraint, CASCADE, fungsi, trigger; berjalan dalam transaksi yang di-ROLLBACK |
| `alat/buat_hash.py` | Pembuat hash PBKDF2 akun demo (`--cek` memeriksa `seed.sql`) |

> Gunakan database khusus (`siagapanas`). `setup.sql` menjalankan `DROP SCHEMA public CASCADE`.

## Menjalankan

**Mac/Linux (PostgreSQL di Docker, tanpa psql di host):**

```bash
docker compose up -d
bash alat/siapkan-db.sh          # setup -> functions -> seed -> uji; berhenti di galat pertama
```

Dengan psql lokal: `USE_LOCAL_PSQL=1 PGHOST=localhost PGPORT=5433 PGPASSWORD=... bash alat/siapkan-db.sh`.

**Windows (psql dari instalasi PostgreSQL), urutan wajib:**

```bat
cd database
psql -U postgres -d siagapanas -v ON_ERROR_STOP=1 -f setup.sql
psql -U postgres -d siagapanas -v ON_ERROR_STOP=1 -f functions.sql
psql -U postgres -d siagapanas -v ON_ERROR_STOP=1 -f seed.sql
psql -U postgres -d siagapanas -v ON_ERROR_STOP=1 -f tests\uji_db.sql
```

Database `siagapanas` harus sudah ada (`createdb -U postgres siagapanas`). Akhir uji mencetak `uji_db: SEMUA LULUS`.
`seed.sql` dan `functions.sql` boleh diulang kapan saja; `setup.sql` mengosongkan semuanya.

## Konvensi

- Waktu: `timestamp` tanpa zona berisi waktu WIB (`fn_sekarang_wib()`, `fn_hari_ini_wib()`).
- Pengukuran: `double precision`. Level risiko: `smallint` 0..4.
- Enum: kolom `text` + `CHECK` dengan nilai DB dari `docs/kontrak-domain.md`.
- Fungsi `st_insert_*` mengembalikan id; `st_update_*`, `st_delete_*` mengembalikan jumlah baris (0 = tidak ditemukan).
- Rentang waktu `[dari, sampai)`; parameter `NULL` berarti tanpa batas.
- Pelanggaran constraint dilempar apa adanya: `23505` unik, `23514` CHECK, `23503` FK, `23502` NOT NULL; argumen tak sah: `22023`.

## ERD

```mermaid
erDiagram
    pengguna ||--o{ lokasi : "dibuat_oleh (SET NULL)"
    pengguna ||--o{ insiden : "dicatat_oleh (SET NULL)"
    pengguna ||--o{ checklist_aksi : "dicentang_oleh (SET NULL)"
    lokasi ||--o{ kelompok_rentan : "CASCADE"
    lokasi ||--o{ kegiatan : "CASCADE"
    lokasi ||--o{ pembacaan_cuaca : "CASCADE"
    lokasi ||--o{ penilaian_risiko : "CASCADE"
    lokasi ||--o{ checklist_aksi : "CASCADE"
    lokasi ||--o{ insiden : "CASCADE"
    kegiatan ||--o{ penilaian_risiko : "kegiatan_id (SET NULL)"
    ambang_risiko ||--o{ ambang_wbgt : "level"
    ambang_risiko ||--o{ aksi_rekomendasi : "level"
    aksi_rekomendasi ||--o{ checklist_aksi : "CASCADE"

    pengguna {
        int id PK
        text username UK
        text password_hash
        text nama
        text peran "admin|petugas"
        bool aktif
        timestamp dibuat_pada
    }
    lokasi {
        int id PK
        text nama "1-80"
        text jenis "sekolah|puskesmas|tempat_kerja|olahraga"
        text alamat
        double lat "-90..90"
        double lon "-180..180"
        int dibuat_oleh FK
        timestamp dibuat_pada
        timestamp diperbarui_pada
    }
    kelompok_rentan {
        int id PK
        int lokasi_id FK
        text kategori "anak|lansia|ibu_hamil|penyakit_kronis|pekerja_lapangan"
        int jumlah ">=0"
    }
    kegiatan {
        int id PK
        int lokasi_id FK
        text nama
        timestamp mulai
        timestamp selesai "selesai > mulai"
        text intensitas "ringan|sedang|berat"
        bool luar_ruang
        text jenis_olahraga "NULL atau lari|sepak_bola|bersepeda|hiking|lainnya"
        text profil_peserta "NULL atau terlatih|belum_terlatih"
        int jumlah_peserta ">=0"
        text status "terjadwal|dipindah|dibatalkan|selesai"
        timestamp dibuat_pada
        timestamp diperbarui_pada
    }
    pembacaan_cuaca {
        int id PK
        int lokasi_id FK
        timestamp waktu "UK dengan lokasi_id"
        double suhu_c
        double kelembapan "0..100"
        double suhu_semu_c
        double indeks_uv
        timestamp diambil_pada
    }
    penilaian_risiko {
        int id PK
        int lokasi_id FK
        int kegiatan_id FK "NULL = penilaian umum"
        timestamp waktu
        text metode "heat_index|wbgt"
        double nilai_c
        smallint level_dasar "0..4"
        smallint level_efektif "0..4, >= level_dasar"
        timestamp dibuat_pada
    }
    ambang_risiko {
        smallint level PK "0..4"
        text nama
        double hi_min_c
        double hi_max_c
        text warna_hex
    }
    ambang_wbgt {
        int id PK
        text profil_peserta "terlatih|belum_terlatih"
        smallint level FK "UK dengan profil_peserta"
        double wbgt_min_c "inklusif, baris pertama 0"
        double wbgt_max_c "inklusif, NULL = terbuka"
        text aksi_singkat
    }
    aksi_rekomendasi {
        int id PK
        text jenis_lokasi
        smallint level FK
        int urutan "UK (jenis_lokasi, level, urutan)"
        text teks
        text sumber
    }
    checklist_aksi {
        int id PK
        int lokasi_id FK
        date tanggal
        int aksi_id FK "UK (lokasi_id, tanggal, aksi_id)"
        bool selesai
        int dicentang_oleh FK
        timestamp waktu_centang
    }
    insiden {
        int id PK
        int lokasi_id FK
        timestamp waktu
        text kategori "pingsan|dehidrasi|kram_panas|kelelahan_panas|heat_stroke|lainnya"
        int jumlah_orang ">=1"
        text tindakan
        int dicatat_oleh FK
    }
    kota_referensi {
        int id PK
        text nama UK
        text provinsi
        double lat
        double lon
    }
```

Index: `(lokasi_id, waktu DESC)` pada `pembacaan_cuaca`, `penilaian_risiko`, `insiden`; `(lokasi_id, mulai)` pada `kegiatan`.
`kota_referensi` berdiri sendiri (tabel referensi untuk Jelajah Kota).

## Catatan perilaku fungsi yang penting bagi lapisan Data

- `st_simpan_penilaian` idempoten: baris lama pada (lokasi, kegiatan, waktu, metode) yang sama diganti, jadi penyegaran 10 menit tidak menggandakan data.
- `st_select_checklist_harian` memakai level yang **tepat sama** dengan `p_level` (bukan kumulatif).
- `fn_ringkasan_bulanan` mengembalikan satu baris; "hari per level" memakai level efektif tertinggi harian dari penilaian `heat_index` umum (`kegiatan_id` NULL).
- Akun demo dan password ada di `docs/kontrak-domain.md`; hash dibuat `alat/buat_hash.py`.
