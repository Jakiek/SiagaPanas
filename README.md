# SiagaPanas

**Perencana risiko panas ekstrem** untuk sekolah, puskesmas, tempat kerja, dan penyelenggara olahraga/outdoor.
Junior Project (Pemrograman Berorientasi Objek), Departemen Teknik Elektro dan Teknologi Informasi, Universitas Gadjah Mada.

| | |
|---|---|
| Nama | Naufal Dzaky |
| NIU | 543697 |
| Peran | Architect, backend, frontend |
| Tema | Climate Action (SDG 13.1, adaptasi bahaya iklim) |

> README ini masih kerangka dan akan dilengkapi seiring pengerjaan (lihat `docs/rancangan/SiagaPanas_Junpro.md`).

## Struktur

```
src/SiagaPanas.Core   logika domain, kalkulator heat index & WBGT, layanan cuaca (net10.0)
src/SiagaPanas.Data   repositori PostgreSQL via Npgsql (net10.0)
src/SiagaPanas.App    aplikasi desktop WinForms (net10.0-windows)
src/SiagaPanas.Api    Web API read-only (ASP.NET Core Minimal API)
tests/SiagaPanas.Tests  xUnit
database/             skrip SQL
```

## Menjalankan (sementara)

```bash
dotnet build SiagaPanas.slnx
dotnet test SiagaPanas.slnx
```
