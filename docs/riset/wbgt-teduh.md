# WBGT tanpa beban surya ("teduh") dan ambang sinar matahari

Tanggal akses: 5 Des 2026

## Jawaban singkat
Rencana hibrida: jam dengan DNI ≥ 120 W/m² memakai sWBGT BoM; jam lain memakai `WBGT_teduh = 0.7·Tw + 0.3·Ta`, dengan Tw dari rumus Stull (2011). Status per butir:
1. Rumus ISO 7243 dan pendekatan Tg ≈ Ta: **terverifikasi** lewat sumber otoritatif (OSHA Technical Manual dan NIOSH 2016-106). Teks ISO 7243:2017 sendiri berbayar, tidak dibaca.
2. Rumus Stull: **sebagian**. Koefisien dikonfirmasi dari implementasi pihak ketiga (reskit), bukan teks makalah (situs AMS, UBC, eScholarship memblokir akses otomatis). Rentang validitas dan galat: dari dokumentasi NCL (UCAR) dan evaluasi independen Romps (2026), bukan abstrak asli. Belum terverifikasi dari makalah primer.
3. Tnw vs Tw psikrometrik: **tidak ada angka bias dari sumber primer**. Ada pernyataan kualitatif (NIOSH, Romps), lihat bawah.
4. WMO 120 W/m²: **terverifikasi** di WMO Codes Registry; teks WMO-No. 8 bab 8 tidak dibaca langsung.
5. Open-Meteo: **terverifikasi** (dokumentasi + satu request nyata).
6. Tabel sanity check: dihitung, lihat bawah.

## 1. Rumus WBGT ISO 7243 / OSHA / NIOSH
- Dengan beban surya (luar ruang): `WBGT = 0.7·Tnw + 0.2·Tg + 0.1·Ta`. Tanpa beban surya (dalam ruang atau tanpa radiasi surya): `WBGT = 0.7·Tnw + 0.3·Tg`.
- OSHA Technical Manual, Section III, Chapter 4: https://www.osha.gov/otm/section-3-health-hazards/chapter-4 (diakses 5 Des 2026). Kutipan: "the globe and the dry-bulb should be equal without radiant heat" (dibaca lewat ringkasan WebFetch, bukan salinan verbatim; cek ulang bila dikutip di laporan).
- NIOSH Criteria for a Recommended Standard: Occupational Exposure to Heat and Hot Environments, DHHS (NIOSH) Pub. 2016-106, bagian 9 (indeks WBGT): https://www.cdc.gov/niosh/docs/2016-106/pdfs/2016-106.pdf (PDF dibaca langsung). Kutipan: "WBGT = 0.7tnwb + 0.3tg" (dalam ruang) dan "WBGT = 0.7tnwb + 0.2tg + 0.1ta" (luar ruang).
- Tg ≈ Ta tanpa radiasi: OSHA menyatakan Tg dan Tdb sama bila tidak ada panas radiasi. Maka tanpa surya `0.3·Tg ≈ 0.3·Ta`, yaitu `WBGT ≈ 0.7·Tnw + 0.3·Ta`. Ini turunan penyusun dari dua rumus di atas, bukan rumus yang tertulis di ISO. Catatan: tanpa beban surya, Tg masih bisa di atas Ta bila ada radiasi gelombang panjang (permukaan panas, bangunan); asumsi Tg = Ta berlaku untuk malam/teduh terbuka.
- Permenaker 5/2018 (ISBB) tidak diperiksa.

## 2. Stull (2011)
- Rujukan: Stull, R., 2011, "Wet-Bulb Temperature from Relative Humidity and Air Temperature", J. Appl. Meteor. Climatol. 50(11), 2267-2269, DOI 10.1175/JAMC-D-11-0143.1. Halaman AMS memberi HTTP 403.
- Rumus (T dalam °C, RH dalam %, tekanan permukaan laut standar):
  `Tw = T·atan(0.151977·(RH+8.313659)^0.5) + atan(T+RH) − atan(RH−1.676331) + 0.00391838·RH^1.5·atan(0.023101·RH) − 4.686035`
  (atan dalam radian). Sumber koefisien: https://ethos-reskit.readthedocs.io/en/latest/reference/util/wet_bulb_temperature.html (sekunder, kode yang merujuk Stull 2011). Karena koefisien tidak dibandingkan dengan teks makalah, **belum terverifikasi dari primer**; uji unit sebaiknya membandingkan dengan nilai contoh di bawah.
- Rentang validitas: RH 5-99 %, T −20 sampai 50 °C, kecuali kombinasi RH rendah dan dingin. Sumber: NCL/UCAR https://www.ncl.ucar.edu/Document/Functions/Contributed/wetbulb_stull.shtml. Kutipan: "valid for relative humidities between 5% and 99%" (sekunder).
- Galat: NCL menulis rentang −1 sampai 0.65 °C, rata-rata galat absolut < 0.3 °C (sekunder). Romps (2026), J. Appl. Meteor. Climatol. 65(2), DOI 10.1175/jamc-d-25-0130.1, https://escholarship.org/uc/item/0wb0q1wg: galat maksimum Stull 0.3 K pada evaluasi terhadap data pengamatan. Hasil tersebut independen tetapi bukan teks Stull. Sebuah hasil pencarian menyebut "< 0.38 °C" dari teks OCR yang rusak; **bertentangan, belum diputuskan**. Romps juga mencatat Stull tidak menyatakan definisi wet-bulb mana yang diaproksimasi dan tidak memuat tekanan udara (Yogyakarta ±106 m, selisih tekanan kecil).
- Contoh hitung (Python, presisi penuh; 0.7·Tw+0.3·Ta dan sWBGT BoM sebagai pembanding):

| T (°C) | RH (%) | Tw Stull (°C) | 0.7·Tw+0.3·Ta (°C) | sWBGT BoM (°C) |
|---|---|---|---|---|
| 27 | 82 | 24.53 | 25.27 | 30.70 |
| 24 | 90 | 22.71 | 23.10 | 28.07 |
| 33 | 55 | 25.80 | 27.96 | 33.48 |

## 3. Tnw vs Tw psikrometrik
- Tidak ditemukan sumber primer yang memberi angka bias umum. Liljegren (2008) tidak dibuka.
- NIOSH 2016-106 bagian 5.1.2: Tnw diukur dengan sensor berkain basah "exposed only to the natural prevailing air movement"; Tpwb dengan aliran udara paksa tinggi (psikrometer). Keduanya didefinisikan berbeda.
- Romps (2026): "The natural wet/ice-bulb temperature depends on the details of the setup" (tidak bisa diturunkan secara teori umum; mencakup angin dan radiasi, termasuk gelombang pendek). Jadi memakai Tw psikrometrik sebagai pengganti Tnw adalah aproksimasi tanpa bias terkuantifikasi dari sumber primer. Secara fisik Tnw ≥ Tpwb bila angin lemah atau ada radiasi; tanpa radiasi dan angin, selisih kecil, tetapi ini penalaran, **belum terverifikasi**.

## 4. WMO sinar matahari
- WMO Codes Registry (WMDR): https://codes.wmo.int/wmdr/ObservedVariableAtmosphere/270. Kutipan: "the threshold being 120 W m-2 of direct solar irradiance". Istilah: "sunshine duration", ambang "bright sunshine"; irradians langsung pada bidang tegak lurus sinar (normal).
- WMO-No. 8 (CIMO Guide) Vol. I bab 8: teks bab tidak dibaca. JMA (CP7) menyebut definisi diadopsi 2003. **Angka 120 W/m² terverifikasi di registri resmi WMO; kutipan bab 8 belum.**
- Peringatan: sumber WMO mendefinisikan "waktu", bukan "kondisi jam". Memakai DNI jam ≥ 120 sebagai ambang sWBGT adalah keputusan desain.

## 5. Open-Meteo
- Dokumentasi: https://open-meteo.com/en/docs. `direct_normal_irradiance` (hourly), satuan W/m², "Preceding hour mean" (rata-rata jam sebelumnya, bukan nilai sesaat); `is_day` instan, "1 if the current time step has daylight, 0 at night."
- Request (diakses 5 Des 2026):
  `https://api.open-meteo.com/v1/forecast?latitude=-7.7956&longitude=110.3695&hourly=temperature_2m,relative_humidity_2m,direct_normal_irradiance,is_day&forecast_days=1&timezone=Asia/Jakarta`
- Respons: grid ter-snap ke -7.768, 110.392, elevasi 106 m, zona GMT+7, tanggal 2026-12-05. Satuan DNI "W/m²".
- DNI 24 jam (W/m², 00:00..23:00): 0, 0, 0, 0, 0, 0, 116.3, 397.0, 539.0, 612.4, 607.2, 619.2, 603.1, 763.2, 787.5, 568.6, 388.2, 246.3, 55.7, 0, 0, 0, 0, 0.
- Catatan: karena rata-rata jam sebelumnya, nilai 06:00 (116.3) adalah rata-rata 05:00-06:00, dan 18:00 (55.7) rata-rata 17:00-18:00.

## 6. Uji kewajaran hibrida (data nyata di atas)
Aturan: DNI ≥ 120 → sWBGT; selain itu `0.7·Tw_Stull + 0.3·Ta`. Level ACSM Kategori 3 dari seed `ambang_wbgt` di `wbgt-acsm-2023.md` (WBGT dibulatkan 1 desimal; 0 = Normal ... 4 = Batalkan). TL = terlatih, BT = belum terlatih. Kolom sWBGT ditampilkan sebagai pembanding.

| Jam | T | RH | DNI | is_day | Tw Stull | sWBGT | Metode | WBGT hibrida | Level TL | Level BT |
|---|---|---|---|---|---|---|---|---|---|---|
| 00:00 | 25.3 | 91 | 0.0 | 0 | 24.13 | 29.78 | teduh | **24.48** | 0 | 1 |
| 01:00 | 25.3 | 89 | 0.0 | 0 | 23.85 | 29.53 | teduh | **24.29** | 0 | 1 |
| 02:00 | 24.9 | 90 | 0.0 | 0 | 23.60 | 29.16 | teduh | **23.99** | 0 | 1 |
| 03:00 | 24.5 | 91 | 0.0 | 0 | 23.34 | 28.79 | teduh | **23.69** | 0 | 1 |
| 04:00 | 24.7 | 89 | 0.0 | 0 | 23.26 | 28.80 | teduh | **23.69** | 0 | 1 |
| 05:00 | 24.7 | 90 | 0.0 | 0 | 23.40 | 28.92 | teduh | **23.79** | 0 | 1 |
| 06:00 | 25.1 | 89 | 116.3 | 1 | 23.66 | 29.28 | teduh | **24.09** | 0 | 1 |
| 07:00 | 26.8 | 83 | 397.0 | 1 | 24.48 | 30.59 | sWBGT | **30.59** | 3 | 4 |
| 08:00 | 27.7 | 79 | 539.0 | 1 | 24.78 | 31.14 | sWBGT | **31.14** | 3 | 4 |
| 09:00 | 28.3 | 76 | 612.4 | 1 | 24.91 | 31.44 | sWBGT | **31.44** | 3 | 4 |
| 10:00 | 29.3 | 71 | 607.2 | 1 | 25.10 | 31.89 | sWBGT | **31.89** | 3 | 4 |
| 11:00 | 30.2 | 67 | 619.2 | 1 | 25.31 | 32.33 | sWBGT | **32.33** | 4 | 4 |
| 12:00 | 30.5 | 65 | 603.1 | 1 | 25.26 | 32.35 | sWBGT | **32.35** | 4 | 4 |
| 13:00 | 31.0 | 61 | 763.2 | 1 | 25.06 | 32.25 | sWBGT | **32.25** | 3 | 4 |
| 14:00 | 30.8 | 62 | 787.5 | 1 | 25.05 | 32.19 | sWBGT | **32.19** | 3 | 4 |
| 15:00 | 30.1 | 63 | 568.6 | 1 | 24.58 | 31.54 | sWBGT | **31.54** | 3 | 4 |
| 16:00 | 29.0 | 68 | 388.2 | 1 | 24.36 | 31.05 | sWBGT | **31.05** | 3 | 4 |
| 17:00 | 28.5 | 72 | 246.3 | 1 | 24.50 | 31.07 | sWBGT | **31.07** | 3 | 4 |
| 18:00 | 27.2 | 79 | 55.7 | 0 | 24.30 | 30.53 | teduh | **25.17** | 0 | 1 |
| 19:00 | 26.6 | 84 | 0.0 | 0 | 24.43 | 30.48 | teduh | **25.08** | 0 | 1 |
| 20:00 | 26.4 | 86 | 0.0 | 0 | 24.52 | 30.51 | teduh | **25.08** | 0 | 1 |
| 21:00 | 26.2 | 88 | 0.0 | 0 | 24.60 | 30.52 | teduh | **25.08** | 0 | 1 |
| 22:00 | 25.9 | 90 | 0.0 | 0 | 24.58 | 30.41 | teduh | **24.98** | 0 | 1 |
| 23:00 | 25.6 | 91 | 0.0 | 0 | 24.42 | 30.16 | teduh | **24.78** | 0 | 1 |

## Pembacaan hasil (sanity check)
- Malam sampai 06:00 dan 18:00-23:00: WBGT hibrida 23.7-25.2 °C, level TL 0 dan BT 1. sWBGT murni di jam itu 28.8-30.5 °C (level BT 3-4), jadi perbaikan yang diharapkan terjadi.
- 07:00-10:00 (DNI 397-612): tetap sWBGT 30.6-31.9 °C, jadi TL level 3 dan BT level 4 (batalkan). Pagi cerah **belum** menjadi layak; hanya jam sebelum DNI melewati 120 yang membaik. Ini mengikuti aturan, bukan kesalahan hitung.
- Siang 11:00-12:00 sWBGT 32.33 dan 32.35 (dibulatkan 32.3): TL level 4 (batalkan). 13:00 = 32.2499 (dibulatkan 32.2) dan 14:00 = 32.19: TL level 3. Level siang berada tepat di batas 32.3, jadi sangat sensitif terhadap pembulatan; BT level 4 sepanjang 07:00-17:00.
- Lonjakan tajam di batas ambang: 17:00 (DNI 246) memakai sWBGT 31.07, sedangkan 18:00 (DNI 55.7) langsung 25.17, selisih sekitar 6 °C. Ambang keras 120 W/m² menghasilkan loncatan; pertimbangkan interpolasi linier atas DNI bila perlu (usulan, belum diteliti).
- sWBGT di jam teduh sudah membengkak sekitar 5-6 °C dibanding hibrida karena mengasumsikan radiasi sedang.

## Peringatan
1. Koefisien Stull belum dicocokkan dengan teks makalah; nilai 3 contoh di atas harus dipakai sebagai uji unit hanya setelah koefisien dikonfirmasi.
2. `0.7·Tw + 0.3·Ta` mengabaikan radiasi inframerah dari langit/tanah dan angin; ini perkiraan, bukan WBGT terukur. Jangan memakai label "WBGT terukur" (lihat `swbgt-bom.md`).
3. Ambang 120 W/m² untuk DNI hanya nilai rata-rata jam sebelumnya; awan sesaat tidak terwakili.
4. Hasil ini belum menguji kesesuaian hibrida terhadap WBGT yang diukur di lapangan.
