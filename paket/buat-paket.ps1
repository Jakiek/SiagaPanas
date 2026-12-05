# Membuat paket distribusi SiagaPanas-1.0.zip (publish App dan Api single-file win-x64).
# Pemakaian: powershell -ExecutionPolicy Bypass -File paket\buat-paket.ps1
$ErrorActionPreference = 'Stop'

$Root   = Split-Path -Parent $PSScriptRoot
$Nama   = 'SiagaPanas-1.0'
$Dist   = Join-Path $Root 'dist'
$Paket  = Join-Path $Dist $Nama
$Zip    = Join-Path $Dist "$Nama.zip"

Set-Location $Root

function Publish-Proyek([string]$Csproj, [string]$Tujuan) {
    Write-Host "==> Publish $Csproj"
    dotnet publish $Csproj -c Release -r win-x64 --self-contained `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
        -o $Tujuan
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish gagal untuk $Csproj (kode $LASTEXITCODE). Paket tidak lengkap."
    }
}

Write-Host "==> Menyiapkan folder $Paket"
if (Test-Path $Paket) { Remove-Item $Paket -Recurse -Force }
New-Item -ItemType Directory -Force -Path (Join-Path $Paket 'app'), (Join-Path $Paket 'api'), (Join-Path $Paket 'database') | Out-Null

Publish-Proyek (Join-Path $Root 'src\SiagaPanas.App\SiagaPanas.App.csproj') (Join-Path $Paket 'app')
Publish-Proyek (Join-Path $Root 'src\SiagaPanas.Api\SiagaPanas.Api.csproj') (Join-Path $Paket 'api')

Write-Host "==> Menyalin skrip SQL"
foreach ($f in 'setup.sql', 'functions.sql', 'seed.sql') {
    $src = Join-Path $Root "database\$f"
    if (Test-Path $src) {
        Copy-Item $src (Join-Path $Paket "database\$f") -Force
    } else {
        Write-Warning "database\$f belum ada, dilewati"
    }
}

Write-Host "==> Menyalin panduan dan contoh konfigurasi"
$Panduan = Join-Path $Root 'PANDUAN_PENGGUNAAN.md'
if (Test-Path $Panduan) {
    Copy-Item $Panduan (Join-Path $Paket 'PANDUAN_PENGGUNAAN.md') -Force
} else {
    Write-Warning 'PANDUAN_PENGGUNAAN.md belum ada, dilewati'
}
$Contoh = Join-Path $Root 'src\SiagaPanas.App\appsettings.example.json'
Copy-Item $Contoh (Join-Path $Paket 'app\appsettings.example.json') -Force
Copy-Item $Contoh (Join-Path $Paket 'api\appsettings.example.json') -Force
# appsettings.json bawaan publish Api berisi GANTI_PASSWORD; dibuang agar Jalankan-API.bat meminta pengguna mengisinya.
Remove-Item (Join-Path $Paket 'api\appsettings.json'), (Join-Path $Paket 'api\appsettings.Development.json') -ErrorAction SilentlyContinue

Write-Host "==> Menyalin file .bat"
foreach ($b in 'Jalankan-SiagaPanas.bat', 'Jalankan-API.bat', 'Siapkan-Database.bat') {
    Copy-Item (Join-Path $PSScriptRoot $b) $Paket -Force
}

Write-Host "==> Membuat zip"
if (Test-Path $Zip) { Remove-Item $Zip -Force }
Compress-Archive -Path $Paket -DestinationPath $Zip -Force

$Ukuran = (Get-Item $Zip).Length
Write-Host "==> Selesai"
Write-Host "Paket : $Zip"
Write-Host ("Ukuran: {0:N2} MB ({1} byte)" -f ($Ukuran / 1MB), $Ukuran)
