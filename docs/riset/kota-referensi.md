# 12 kota referensi untuk Jelajah Kota

Tanggal akses: 5 Des 2026

## Jawaban singkat
12 kota tersebar di 6 wilayah. Koordinat diambil langsung dari `https://geocoding-api.open-meteo.com/v1/search?name=<kota>&count=1&language=id&format=json` (hasil pertama, WGS84). Status koordinat: **terverifikasi** (dipanggil 5 Des 2026). Status alasan "panas": 6 kota (Surabaya, Pontianak, Jakarta, Medan, Palu, Kupang) ada dalam daftar suhu tertinggi harian BMKG sebagaimana dikutip media (**belum terverifikasi di situs BMKG sendiri**, hanya sumber sekunder); Banjarmasin memakai stasiun terdekat; 5 kota lain (Pekanbaru, Semarang, Makassar, Ambon, Jayapura) dipilih untuk sebaran wilayah dan tidak ditemukan di daftar yang dibaca.

Catatan: `provinsi` di bawah memakai nama baku; geocoding mengembalikan variasi (mis. "Daerah Tingkat I Nusa Tenggara Timur", "Propinsi Maluku"). Koordinat di bawah adalah titik pusat kota, bukan stasiun BMKG.

| # | nama | provinsi | lat | lon | wilayah | alasan / sumber |
|---|---|---|---|---|---|---|
| 1 | Medan | Sumatera Utara | 3.58333 | 98.66667 | Sumatra | Peringkat 16 suhu maks 33,8 °C (Balai Besar MKG Wil. I), 15-16 Mar 2026 (CNBC Indonesia mengutip BMKG) |
| 2 | Pekanbaru | Riau | 0.51667 | 101.44167 | Sumatra | Kota besar di garis khatulistiwa, lembap; tidak ada di daftar yang dibaca (dipilih untuk sebaran) |
| 3 | Jakarta | DKI Jakarta | -6.21462 | 106.84513 | Jawa | Jakarta Timur (Halim) peringkat 6, 34,5 °C, 15-16 Mar 2026 (CNBC mengutip BMKG); pusat penduduk terbesar |
| 4 | Semarang | Jawa Tengah | -6.99306 | 110.42083 | Jawa | Kota pesisir utara Jawa; tidak ada di daftar yang dibaca (dipilih untuk sebaran) |
| 5 | Surabaya | Jawa Timur | -7.24917 | 112.75083 | Jawa | Peringkat 1, 35,0 °C (Stamet Maritim Tanjung Perak), 15-16 Mar 2026 (CNBC mengutip BMKG) |
| 6 | Pontianak | Kalimantan Barat | -0.03194 | 109.325 | Kalimantan | Peringkat 8, 34,2 °C (Stamet Supadio), 15-16 Mar 2026; tepat di khatulistiwa |
| 7 | Banjarmasin | Kalimantan Selatan | -3.31987 | 114.59075 | Kalimantan | Stasiun terdekat Banjarbaru (Syamsudin Noor) 36,5 °C pada 21 Agustus 2026 (Katadata mengutip BMKG). Banjarmasin sendiri tidak disebut |
| 8 | Palu | Sulawesi Tengah | -0.90833 | 119.87083 | Sulawesi | Stamet Mutiara Sis-Al Jufri 35,3 °C, peringkat 8, 21 Agustus 2026 (Katadata mengutip BMKG; artikel punya inkonsistensi tanggal) |
| 9 | Makassar | Sulawesi Selatan | -5.14861 | 119.43194 | Sulawesi | Kota terbesar Sulawesi; tidak ada di daftar yang dibaca (dipilih untuk sebaran) |
| 10 | Kupang | Nusa Tenggara Timur | -10.17083 | 123.60694 | Bali/Nusa Tenggara | Suhu tertinggi nasional 36,8 °C pada 12 Okt 2025 bersama Kapuas Hulu dan Majalengka (detik mengutip BMKG) |
| 11 | Ambon | Maluku | -3.69583 | 128.18333 | Maluku/Papua | Mewakili Maluku; tidak ada di daftar yang dibaca |
| 12 | Jayapura | Papua | -2.53371 | 140.71812 | Maluku/Papua | Mewakili Papua; tidak ada di daftar yang dibaca (suhu 37,6 °C pada 14 Okt 2025 tercatat di Boven Digoel, Papua, bukan kota ini) |

## Sumber
- CNBC Indonesia, "Panas Mendidih! Ini 20 Kota RI dengan Suhu Tertinggi Menurut BMKG": https://www.cnbcindonesia.com/lifestyle/20260316155903-33-719491/panas-mendidih-ini-20-kota-ri-dengan-suhu-tertinggi-menurut-bmkg (data 15 Mar 2026 07.00 s.d. 16 Mar 2026 07.00 WIB)
- Katadata, "10 Daftar Wilayah Terpanas di Indonesia Menurut BMKG pada 21 Agustus 2026": https://katadata.co.id/lifestyle/varia/6a87f60b33fb1/10-daftar-wilayah-terpanas-di-indonesia-menurut-bmkg-pada-21-agustus-2026
- detikHealth, "Daftar Wilayah RI dengan Suhu Terpanas...": https://health.detik.com/berita-detikhealth/d-8163383/daftar-wilayah-ri-dengan-suhu-terpanas-ada-yang-capai-37-derajat-celcius . Kutipan: "suhu tertinggi tercatat sebesar 36,8 derajat celcius di Kapuas Hulu"
- BMKG, Anomali suhu udara rata-rata 2025 (konteks): https://www.bmkg.go.id/iklim/anomali-suhu-udara/anomali-suhu-udara-rata-rata-tahun-2025 ; anomali tertinggi di Stasiun Meteorologi Gewayantana, Flores Timur (+1,09 °C), pemanasan tahun-ke-tahun terbesar di Banda Aceh (+0,87 °C). Keduanya bukan kota yang dipilih.
- Geocoding Open-Meteo (koordinat): URL pada bagian atas, dipanggil dengan curl. Manado dicoba tetapi respons gagal (bukan JSON), tidak dipakai.

## Seed ringkas
`(nama, provinsi, lat, lon)`: Medan/Sumatera Utara/3.58333/98.66667; Pekanbaru/Riau/0.51667/101.44167; Jakarta/DKI Jakarta/-6.21462/106.84513; Semarang/Jawa Tengah/-6.99306/110.42083; Surabaya/Jawa Timur/-7.24917/112.75083; Pontianak/Kalimantan Barat/-0.03194/109.325; Banjarmasin/Kalimantan Selatan/-3.31987/114.59075; Palu/Sulawesi Tengah/-0.90833/119.87083; Makassar/Sulawesi Selatan/-5.14861/119.43194; Kupang/Nusa Tenggara Timur/-10.17083/123.60694; Ambon/Maluku/-3.69583/128.18333; Jayapura/Papua/-2.53371/140.71812.
