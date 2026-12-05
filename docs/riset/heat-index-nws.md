# Heat index NOAA/NWS

Tanggal akses: 5 Des 2026

## Jawaban singkat
Rumus, dua penyesuaian, dan rumus sederhana **terverifikasi** dari halaman WPC NWS. Kategori (Caution s.d. Extreme Danger) terverifikasi dari halaman NWS Amarillo; batas °C adalah konversi (dibulatkan 1 desimal). Delapan nilai acuan dibaca dari bagan resmi NWS (gambar `heatindexchart-650-2024.jpg`) dan dicocokkan dengan regresi (selisih ≤0.5 °F, sesuai pembulatan bagan).

## Sumber
- Rumus: https://www.wpc.ncep.noaa.gov/html/heatindex_equation.shtml (terakhir diubah 12 Mei 2022)
- Kategori: https://www.weather.gov/ama/heatindex
- Bagan: https://www.weather.gov/safety/heat-index (gambar https://www.weather.gov/images/safety/heatindexchart-650-2024.jpg)
- Kutipan: "In practice, the simple formula is computed first and the result averaged with the temperature."
- Kutipan: "Heat stroke highly likely" (Extreme Danger)

## Algoritma (T = °F, RH = %)
1. Rumus sederhana: `HI = 0.5 × (T + 61.0 + ((T − 68.0) × 1.2) + (RH × 0.094))`.
2. Rata-ratakan dengan T: jika `(HI_sederhana + T)/2 ≥ 80 °F`, pakai regresi Rothfusz (di bawah) beserta penyesuaian. Jika tidak, HI = HI sederhana.
3. Regresi Rothfusz (HI dalam °F; akurasi ±1.3 °F menurut NWS Amarillo):
   `HI = −42.379 + 2.04901523·T + 10.14333127·RH − 0.22475541·T·RH − 0.00683783·T·T − 0.05481717·RH·RH + 0.00122874·T·T·RH + 0.00085282·T·RH·RH − 0.00000199·T·T·RH·RH`
4. Penyesuaian 1 (dikurangkan dari HI): jika **RH < 13%** dan **80 ≤ T ≤ 112 °F**:
   `ADJ = ((13 − RH)/4) × SQRT((17 − ABS(T − 95.))/17)`
5. Penyesuaian 2 (ditambahkan ke HI): jika **RH > 85%** dan **80 ≤ T ≤ 87 °F**:
   `ADJ = ((RH − 85)/10) × ((87 − T)/5)`
6. Keterbatasan (NWS): regresi tidak valid untuk kondisi ekstrem di luar rentang data Steadman. Nilai HI untuk bayangan dan angin ringan; sinar matahari langsung dapat menambah hingga 15 °F.
7. Konversi ke °C: (°F − 32) × 5/9. Kondisi uji ini berlaku di °F; Open-Meteo memberi °C, jadi konversi dulu ke °F.

## Kategori NWS
| Kategori | °F | °C (konversi) | Efek (NWS) |
|---|---|---|---|
| Caution | 80-90 | 26.7-32.2 | Fatigue possible with prolonged exposure and/or physical activity |
| Extreme Caution | 90-103 | 32.2-39.4 | Heat stroke, cramps, or exhaustion possible |
| Danger | 103-124 | 39.4-51.1 | Cramps/exhaustion likely, heat stroke possible |
| Extreme Danger | ≥125 | ≥51.7 | Heat stroke highly likely |

Catatan: halaman memberi "103-124" lalu "125 atau lebih"; nilai di antara 124 dan 125 tidak dinyatakan. Usulan: Danger sampai <125 °F (<51.7 °C). Batas di §6 rancangan (26.7 / 32.2 / 39.4 / 51.7 °C) **cocok** dengan konversi ini. Di bawah 80 °F (26.7 °C) NWS tidak memberi kategori (level 0 "Aman" adalah label SiagaPanas).

## 8 nilai acuan bagan NWS (bagan membulatkan ke bilangan bulat °F; toleransi uji ±1 °F)
| # | T (°F) | RH (%) | HI bagan (°F) | HI bagan (°C) | HI regresi (°F, 2 desimal) | Kategori |
|---|---|---|---|---|---|---|
| 1 | 80 | 40 | 80 | 26.67 | 79.58 (cabang sederhana; rata-rata dengan T = 79.79 < 80) | Caution |
| 2 | 86 | 50 | 88 | 31.11 | 87.89 | Caution |
| 3 | 90 | 60 | 100 | 37.78 | 99.68 | Extreme Caution |
| 4 | 96 | 50 | 108 | 42.22 | 107.64 | Danger |
| 5 | 100 | 40 | 109 | 42.78 | 109.26 | Danger |
| 6 | 86 | 90 | 105 | 40.56 | 105.39 (memakai penyesuaian RH>85) | Danger |
| 7 | 90 | 100 | 132 | 55.56 | 131.64 | Extreme Danger |
| 8 | 96 | 65 | 121 | 49.44 | 121.03 | Danger |

Contoh teks resmi NWS: 96 °F/65% = 121 °F (baris 8); Amarillo: 100 °F/55% = 124 °F (regresi 123.64) dan 100 °F/15% = 96 °F (regresi 95.85; RH 15 > 13, jadi tanpa penyesuaian).
Perhatian: nilai bagan dibaca dari gambar resolusi rendah secara manual dan seluruhnya cocok dengan regresi, namun sebaiknya pembaca memeriksa ulang terhadap gambar.
