@echo off
cd /d "%~dp0app"

if not exist appsettings.json (
    copy /y appsettings.example.json appsettings.json >nul
    echo.
    echo appsettings.json dibuat dari appsettings.example.json.
    echo Buka file app\appsettings.json dengan Notepad, lalu ganti password PostgreSQL
    echo sesuai instalasi Anda, simpan, lalu tekan tombol apa saja di sini.
    echo.
    pause
)

start "" SiagaPanas.exe
