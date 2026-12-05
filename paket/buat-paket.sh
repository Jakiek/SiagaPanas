#!/usr/bin/env bash
# Membuat paket distribusi SiagaPanas-1.0.zip (publish App dan Api single-file win-x64).
# Pemakaian (dari folder mana pun): bash paket/buat-paket.sh
set -euo pipefail

trap 'echo "GAGAL pada baris $LINENO. Paket tidak lengkap." >&2' ERR

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"

NAMA="SiagaPanas-1.0"
DIST="$ROOT/dist"
PAKET="$DIST/$NAMA"
ZIP="$DIST/$NAMA.zip"

echo "==> Menyiapkan folder $PAKET"
rm -rf "$PAKET"
mkdir -p "$PAKET/app" "$PAKET/api" "$PAKET/database"

PUBLISH_FLAGS=(-c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true)

echo "==> Publish App (WinForms)"
dotnet publish "$ROOT/src/SiagaPanas.App/SiagaPanas.App.csproj" "${PUBLISH_FLAGS[@]}" -o "$PAKET/app"

echo "==> Publish Api (Web API)"
dotnet publish "$ROOT/src/SiagaPanas.Api/SiagaPanas.Api.csproj" "${PUBLISH_FLAGS[@]}" -o "$PAKET/api"

echo "==> Menyalin skrip SQL"
for f in setup.sql functions.sql seed.sql; do
  if [ -f "$ROOT/database/$f" ]; then
    cp "$ROOT/database/$f" "$PAKET/database/$f"
  else
    echo "PERINGATAN: database/$f belum ada, dilewati"
  fi
done

echo "==> Menyalin panduan dan contoh konfigurasi"
if [ -f "$ROOT/PANDUAN_PENGGUNAAN.md" ]; then
  cp "$ROOT/PANDUAN_PENGGUNAAN.md" "$PAKET/PANDUAN_PENGGUNAAN.md"
else
  echo "PERINGATAN: PANDUAN_PENGGUNAAN.md belum ada, dilewati"
fi
cp "$ROOT/src/SiagaPanas.App/appsettings.example.json" "$PAKET/app/appsettings.example.json"
cp "$ROOT/src/SiagaPanas.App/appsettings.example.json" "$PAKET/api/appsettings.example.json"
# appsettings.json bawaan publish Api berisi GANTI_PASSWORD; dibuang agar Jalankan-API.bat meminta pengguna mengisinya.
rm -f "$PAKET/api/appsettings.json" "$PAKET/api/appsettings.Development.json"

echo "==> Menyalin file .bat"
cp "$SCRIPT_DIR/Jalankan-SiagaPanas.bat" "$PAKET/"
cp "$SCRIPT_DIR/Jalankan-API.bat" "$PAKET/"
cp "$SCRIPT_DIR/Siapkan-Database.bat" "$PAKET/"

echo "==> Membuat zip"
rm -f "$ZIP"
(cd "$DIST" && zip -r -X -q "$NAMA.zip" "$NAMA")

echo "==> Selesai"
echo "Paket : $ZIP"
echo "Ukuran: $(ls -lh "$ZIP" | awk '{print $5}') ($(wc -c < "$ZIP" | tr -d ' ') byte)"
