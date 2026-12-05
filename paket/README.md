# Paket Distribusi SiagaPanas

Folder ini berisi skrip untuk membuat paket instalasi `SiagaPanas-1.0.zip`.

**Membuat paket di Mac:** jalankan `bash paket/buat-paket.sh` dari folder proyek.

**Membuat paket di Windows:** jalankan `powershell -ExecutionPolicy Bypass -File paket\buat-paket.ps1` dari folder proyek.

Hasilnya ada di `dist/SiagaPanas-1.0.zip`. Isi zip:

- `app/`: aplikasi desktop `SiagaPanas.exe` (single-file, win-x64, sudah termasuk .NET).
- `api/`: Web API `SiagaPanas.Api.exe`.
- `database/`: skrip `setup.sql`, `functions.sql`, dan `seed.sql`.
- `Siapkan-Database.bat`: membuat database `siagapanas` dan menjalankan ketiga skrip SQL.
- `Jalankan-SiagaPanas.bat`: menjalankan aplikasi desktop.
- `Jalankan-API.bat`: menjalankan Web API di `http://localhost:5080`.
- `PANDUAN_PENGGUNAAN.md`: langkah instalasi dan penggunaan.

Sebelum menjalankan aplikasi, jalankan `Siapkan-Database.bat` lalu isi password PostgreSQL di `appsettings.json`.
