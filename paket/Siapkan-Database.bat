@echo off
setlocal
cd /d "%~dp0"

rem Cari psql: PATH dulu, lalu folder instalasi PostgreSQL 18/17 bawaan.
where psql >nul 2>&1
if not errorlevel 1 goto psql_ada
if exist "C:\Program Files\PostgreSQL\18\bin\psql.exe" goto pakai18
if exist "C:\Program Files\PostgreSQL\17\bin\psql.exe" goto pakai17
echo GAGAL: psql tidak ditemukan.
echo Tambahkan folder bin PostgreSQL ke PATH, misalnya C:\Program Files\PostgreSQL\17\bin
goto gagal

:pakai18
set "PATH=C:\Program Files\PostgreSQL\18\bin;%PATH%"
goto psql_ada
:pakai17
set "PATH=C:\Program Files\PostgreSQL\17\bin;%PATH%"

:psql_ada
set "PGUSER=postgres"
set /p "PGUSER=Masukkan user PostgreSQL (tekan Enter untuk postgres): "
set "PGHOST=localhost"

rem Password diminta sekali (tidak ditampilkan) lalu dipakai semua perintah psql lewat PGPASSWORD.
for /f "usebackq delims=" %%p in (`powershell -NoProfile -Command "$s = Read-Host 'Password PostgreSQL' -AsSecureString; [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($s))"`) do set "PGPASSWORD=%%p"

echo.
echo Membuat database siagapanas (jika belum ada)...
psql -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname='siagapanas'" | findstr 1 >nul
if errorlevel 1 (
    psql -d postgres -v ON_ERROR_STOP=1 -c "CREATE DATABASE siagapanas"
    if errorlevel 1 goto gagal
) else (
    echo Database siagapanas sudah ada, isinya akan dibuat ulang.
)

echo.
echo Menjalankan database\setup.sql ...
psql -d siagapanas -v ON_ERROR_STOP=1 -q -f database\setup.sql
if errorlevel 1 goto gagal

echo Menjalankan database\functions.sql ...
psql -d siagapanas -v ON_ERROR_STOP=1 -q -f database\functions.sql
if errorlevel 1 goto gagal

echo Menjalankan database\seed.sql ...
psql -d siagapanas -v ON_ERROR_STOP=1 -q -f database\seed.sql
if errorlevel 1 goto gagal

echo.
echo ========================================
echo BERHASIL: database siagapanas siap dipakai.
echo Akun demo: admin / SiagaPanas#2026  dan  petugas / Petugas#2026
echo ========================================
set "PGPASSWORD="
pause
exit /b 0

:gagal
set "PGPASSWORD="
echo.
echo ========================================
echo GAGAL: pembuatan database berhenti. Periksa pesan di atas:
echo password user, service PostgreSQL yang harus berjalan, dan file SQL di folder database.
echo ========================================
pause
exit /b 1
