@echo off
cd /d "%~dp0api"

if not exist appsettings.json (
    copy /y appsettings.example.json appsettings.json >nul
    echo.
    echo appsettings.json dibuat dari appsettings.example.json.
    echo Buka file api\appsettings.json dengan Notepad, lalu ganti password PostgreSQL
    echo sesuai instalasi Anda, simpan, lalu tekan tombol apa saja di sini.
    echo.
    pause
)

echo API berjalan di http://localhost:5080 (tutup jendela ini untuk berhenti)
SiagaPanas.Api.exe --urls http://localhost:5080
