@echo off
cd /d "%~dp0api"

if exist appsettings.json goto cek_password
copy /y appsettings.example.json appsettings.json >nul
echo.
echo appsettings.json dibuat dari appsettings.example.json.

:cek_password
rem Password contoh GANTI_PASSWORD belum diganti: buka Notepad dan berhenti sampai diisi.
findstr /c:"GANTI_PASSWORD" appsettings.json >nul
if errorlevel 1 goto jalankan
echo.
echo Password PostgreSQL di api\appsettings.json belum diisi.
echo Notepad akan terbuka. Ganti GANTI_PASSWORD dengan password PostgreSQL Anda,
echo simpan dengan Ctrl+S, tutup Notepad, lalu tekan tombol apa saja di sini.
echo.
start "" notepad appsettings.json
pause
findstr /c:"GANTI_PASSWORD" appsettings.json >nul
if errorlevel 1 goto jalankan
echo.
echo Password masih belum diganti. Isi api\appsettings.json, simpan, lalu jalankan file ini lagi.
pause
exit /b 1

:jalankan
echo API berjalan di http://localhost:5080 (tutup jendela ini untuk berhenti)
SiagaPanas.Api.exe --urls http://localhost:5080
