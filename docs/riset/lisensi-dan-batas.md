# Lisensi library dan batas API

Tanggal akses: 5 Des 2026
Status keseluruhan: **terverifikasi** dari halaman resmi/berkas LICENSE (ScottPlot dan Npgsql dibaca dari LICENSE di GitHub; tidak membuka daftar paket NuGet).

## QuestPDF
- **Lisensi Community**: gratis untuk individu (termasuk proyek komersial di bawah ambang), pembelajaran dan evaluasi, organisasi amal yang memenuhi syarat, institusi akademik (publik atau nirlaba swasta), proyek open source yang memenuhi syarat, dan bisnis kecil dengan "annual gross revenue under USD 1,000,000".
- Tidak memenuhi syarat: "Public-sector entities and publicly traded companies are not eligible, regardless of revenue."
- Larangan: menjual/mensublisensikan perangkat lunak itu sendiri, membuat pustaka PDF pesaing, menghapus pemberitahuan hak milik, memakainya sebagai data latih ML, redistribusi kode sumber. Aplikasi biasa dengan fitur PDF diperbolehkan. Masa transisi bila tak lagi memenuhi syarat: 90 hari.
- **Baris C# persis** (taruh saat aplikasi mulai, sebelum membuat dokumen), kutipan halaman konfigurasi:
  `QuestPDF.Settings.License = LicenseType.Community;`
  (`using QuestPDF.Infrastructure;` untuk `LicenseType`.)
- Sumber: https://www.questpdf.com/license/community.html ; https://www.questpdf.com/license/configuration.html
- Untuk proyek mahasiswa UGM (tugas kuliah, tanpa pendapatan) memenuhi "learning and evaluation"/individu; tetap cantumkan di README bahwa lisensi Community dipakai.

## ScottPlot
- Lisensi **MIT**, "Copyright (c) 2018 Scott Harden / Harden Technologies, LLC". Bebas dipakai, termasuk komersial, dengan menyertakan pemberitahuan hak cipta.
- Sumber: https://raw.githubusercontent.com/ScottPlot/ScottPlot/main/LICENSE

## Npgsql
- Teks berkas LICENSE adalah **PostgreSQL License** (permisif, mirip BSD/MIT): "Copyright (c) 2002-2026, Npgsql"; kutipan: "Permission to use, copy, modify, and distribute this software and its documentation for any purpose, without fee".
- Nama lisensi disimpulkan dari teksnya oleh pembaca halaman; berkas tidak menyebut nama secara eksplisit. Cocokkan dengan metadata paket NuGet bila perlu.
- Sumber: https://raw.githubusercontent.com/npgsql/npgsql/main/LICENSE

## Open-Meteo (API prakiraan dan geocoding)
- **Non-komersial saja untuk API gratis**: "You may only use the free API services for non-commercial purposes." Contoh non-komersial: situs privat/nirlaba tanpa langganan atau iklan, riset di institusi publik, konten edukasi. Contoh komersial: aplikasi dengan langganan atau iklan. Proyek kuliah ini non-komersial.
- **Batas pemakaian gratis** (per alamat IP dan per aplikasi): **600 panggilan/menit, 5.000/jam, 10.000/hari, 300.000/bulan** (batas bulanan menurut halaman "belum diberlakukan"). Pelanggar dapat diblokir tanpa pemberitahuan.
- **Penghitungan panggilan**: 1 request HTTP ≈ 1 panggilan; request dengan >10 variabel cuaca atau rentang >2 minggu per lokasi dihitung pecahan (mis. 2 minggu × 15 variabel = 1,5 panggilan; 4 minggu = 3,0). Halaman harga **tidak menjelaskan** apakah request multi-lokasi dihitung per lokasi; anggap bisa dihitung per lokasi dan beri margin (12 kota × 1 request tiap 10 menit jauh di bawah batas).
- **Atribusi**: data berlisensi CC BY 4.0. "You must include a link next to any location Open-Meteo data are displayed." Contoh: `<a href="https://open-meteo.com/">Weather data by Open-Meteo.com</a>`. Tampilkan di UI aplikasi (footer/halaman Tentang) dan README.
- **Multi-koordinat didukung**: "Multiple coordinates can be comma separated. E.g. &latitude=52.52,48.85&longitude=13.41,2.35." Respons JSON berubah menjadi **array** (satu objek per lokasi, urutan sama dengan input).
- Parameter yang dipakai (nama persis dari dokumen): hourly `temperature_2m`, `relative_humidity_2m`, `apparent_temperature`, `uv_index`; `past_days` 0-92; `forecast_days` 0-16 (default 7).
- **Geocoding**: `https://geocoding-api.open-meteo.com/v1/search` parameter `name` (wajib), `count` (default 10, maks 100), `language`, `format`, `countryCode` opsional; respons memuat `latitude`, `longitude`, `admin1`, `country`. Batas khusus geocoding tidak dinyatakan.
- Sumber: https://open-meteo.com/en/terms ; https://open-meteo.com/en/pricing ; https://open-meteo.com/en/licence ; https://open-meteo.com/en/docs ; https://open-meteo.com/en/docs/geocoding-api
- Kutipan: "You accept to the CC-BY 4.0 licence"
