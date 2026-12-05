# sWBGT Biro Meteorologi Australia (BoM)

Tanggal akses: 5 Des 2026

## Jawaban singkat
Koefisien terverifikasi persis: `WBGT = 0.567 × Ta + 0.393 × e + 3.94`, dengan `e = rh/100 × 6.105 × exp(17.27 × Ta / (237.7 + Ta))`. Ta = suhu bola kering (°C), e = tekanan uap air (hPa), rh = kelembapan relatif (%). Status: **terverifikasi** (halaman resmi BoM).

## Sumber
- https://www.bom.gov.au/info/thermal_stress/ (bagian "About the approximation to the WBGT used by the Bureau of Meteorology")
- Kutipan: "WBGT = 0.567 × Ta + 0.393 × e + 3.94"
- BoM menyebut rumus bersumber dari ACSM, "Prevention of thermal injuries during distance running - Position Stand" (Med J Aust, 1984).

## Keterbatasan (dari BoM)
- Tidak memperhitungkan variasi radiasi matahari dan kecepatan angin; mengasumsikan "moderately high radiation level in light wind conditions".
- Cenderung **melebihkan** (overestimate) saat berawan/berangin, atau saat matahari rendah/di bawah horizon (malam, pagi dini).
- Saat terik penuh dan kelembapan rendah, sedikit **mengurangi** (underestimate).
- BoM memperingatkan pengguna bisa keliru mengira ini WBGT terukur.
- Kutipan: "likely to overestimate the WBGT in cloudy or windy conditions"

## Contoh uji (dihitung dengan Python; hitung ulang di xUnit dengan toleransi ±0.01)
Rumus es = 6.105 × exp(17.27·T/(237.7+T)); e = RH/100 × es.

| # | T (°C) | RH (%) | eksponen | exp | es (hPa) | e (hPa) | 0.567·T | 0.393·e | WBGT (°C) |
|---|---|---|---|---|---|---|---|---|---|
| 1 | 30 | 70 | 17.27×30/267.7 = 1.9354 | 6.9266 | 42.29 | 0.70×42.29 = 29.60 | 17.01 | 11.63 | 17.01+11.63+3.94 = **32.58** |
| 2 | 33 | 60 | 17.27×33/270.7 = 2.1053 | 8.2097 | 50.12 | 0.60×50.12 = 30.07 | 18.71 | 11.82 | 18.71+11.82+3.94 = **34.47** |
| 3 | 35 | 80 | 17.27×35/272.7 = 2.2165 | 9.1755 | 56.02 | 0.80×56.02 = 44.81 | 19.85 | 17.61 | 19.85+17.61+3.94 = **41.40** |
| 4 | 28 | 90 | 17.27×28/265.7 = 1.8199 | 6.1715 | 37.68 | 0.90×37.68 = 33.91 | 15.88 | 13.33 | 15.88+13.33+3.94 = **33.14** |

Nilai tak dibulatkan: 32.5832, 34.4694, 41.3966, 33.1424. Catatan: hitung dari nilai tak dibulatkan agar cocok; menjumlahkan angka yang sudah dibulatkan dapat berbeda ±0.01.
