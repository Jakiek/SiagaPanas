# Fitur panas Garmin dan Strava (analisis pesaing)

Tanggal akses: 5 Des 2026

## Jawaban singkat
1. Garmin: satu-satunya fitur panas bawaan yang ditemukan di dokumentasi resmi adalah **Heat and Altitude Performance Acclimation** (notifikasi aklimatisasi dan koreksi estimasi VO2 max/Training Status saat suhu di atas 22 °C, hanya aktivitas GPS, suhu dari ponsel). Tidak ditemukan WBGT/heat index bawaan, peringatan suhu, maupun rekomendasi batalkan/kurangi acara atau grup. Garmin Health punya kasus mitra (VigiLife SafeGuard, pihak ketiga) untuk pekerja.
2. Strava: halaman aktivitas menampilkan cuaca (data Weather Kit) untuk pelanggan. Tidak ditemukan koreksi panas, peringatan panas, atau rekomendasi keselamatan panas untuk grup/acara. Fitur keselamatan yang ada adalah Beacon (pelacakan lokasi langsung).
3. Klaim tabel pesaing pada dasarnya **masih akurat**, tetapi kurang tepat untuk Garmin (ada fitur aklimatisasi panas, bukan sekadar "cuaca"). Rumusan usulan di bagian akhir. Status: **terverifikasi** untuk yang ditemukan; "tidak ditemukan" bukan bukti mutlak tidak ada (pencarian terbatas pada situs resmi; halaman FAQ support.garmin.com memberi 403 pada pengambilan otomatis).

## 1. Garmin

### Heat and Altitude Performance Acclimation (bawaan)
- Sumber (manual Forerunner 745): https://www8.garmin.com/manuals/webhelp/GUID-2492EDA1-1182-400B-8F43-D8B3211E4F3C/EN-US/GUID-70386BCC-5682-4C5C-9A87-C32AF9B6473B.html
  - Kutipan: "when the temperature is above 22ºC (72ºF)"; ketinggian di atas 800 m (2625 ft).
  - Fungsi: "acclimation notifications and corrections to your VO2 max. estimate and training status".
- Sumber (manual Forerunner 965): https://www8.garmin.com/manuals/webhelp/GUID-0221611A-992D-495E-8DED-1DD448F7A066/EN-US/GUID-70386BCC-5682-4C5C-9A87-C32AF9B6473B.html
  - Kutipan: "available only for GPS activities and requires weather data from your connected phone."
- Halaman yang sama ada untuk banyak seri (fenix 6 Pro, epix Gen 2, Instinct 2, Forerunner 970) dengan judul identik; hasil pencarian menunjukkan fitur ini lintas seri. Nilai persis per model tidak dicek satu per satu (nilai 22 °C dibaca dari FR745 dan FR965).
- Sifat: dampak ke metrik latihan perorangan. Bukan keputusan keselamatan.
- FAQ resmi: https://support.garmin.com/en-US/?faq=PQCtbgWxJ65nRatXoHCmy7 (judul "What Is Heat and Altitude Performance Acclimation?"; isi tidak terbaca, 403).

### Peringatan kesehatan (fenix 8)
- Sumber: https://www8.garmin.com/manuals/webhelp/GUID-EECCAC99-90D6-4AB1-9A3A-EC433D3365E2/EN-US/GUID-EB335B47-6770-4A06-8EEC-8E0355507102.html
- Daftar peringatan: Daily Summary, Stress, Rest, Abnormal Heart Rate, Jet Lag Adviser, Move, Goal. Tidak ada peringatan panas, suhu, atau WBGT.

### WBGT / heat index bawaan
- Tidak ditemukan di dokumentasi resmi Garmin. Hasil pencarian hanya menemukan aplikasi/watch face Connect IQ pihak ketiga (mis. "Ready to Run", CORE Body Temperature Monitor); itu bukan fitur Garmin dan bersumber sekunder, tidak dipakai sebagai dasar.

### Grup/acara dan rekomendasi batalkan/kurangi
- Tidak ditemukan fitur Garmin konsumen yang memberi rekomendasi batalkan/kurangi untuk acara atau grup.
- Garmin Health (B2B) menulis blog tentang mitra: https://www.garmin.com/en-US/blog/health/garmin-health-glimpse-supporting-workers-safety/ (16 Apr 2026).
  - Kutipan: "early insight when heat strain is too high to continue working safely"
  - Itu platform VigiLife SafeGuard (pihak ketiga) yang memakai data detak jantung/kalori dari jam Garmin; Garmin menyatakan jamnya produk konsumen, bukan peralatan keselamatan/medis. Fokus pekerja perorangan, bukan keputusan per kegiatan/profil peserta.

## 2. Strava
- Sumber: https://support.strava.com/en-us/articles/15402044-strava-subscription-features (tertanggal 10 Sep 2026)
  - Kutipan: "Your activity page will display the weather during your activity using data from Weather Kit."
  - Cuaca adalah fitur pelanggan berbayar menurut artikel itu. Tidak ada fitur peringatan panas atau koreksi panas yang tercantum.
- Keselamatan: Strava Beacon, "Live location tracking for safer activities" (artikel yang sama). Bukan keselamatan panas.
- Pencarian di support.strava.com, press.strava.com, communityhub.strava.com: kata "heat" hanya merujuk heatmap. Grade Adjusted Pace: koreksi tanjakan, tidak ada koreksi panas yang ditemukan di sumber resmi. Rekomendasi keselamatan panas untuk grup/acara: tidak ditemukan.
- Catatan sekunder (tidak dipakai sebagai dasar): Runna "Adapt for Heat" adalah produk terpisah, bukan fitur Strava.

## 3. Penilaian klaim tabel (rancangan §1, baris 82)
Klaim lama: "Menampilkan cuaca untuk atlet perorangan; tidak memberi keputusan jalan/batasi/batalkan untuk sebuah acara berdasarkan profil peserta."
- Strava: akurat.
- Garmin: kurang lengkap, karena ada koreksi/aklimatisasi panas pada metrik latihan.

### Rumusan usulan
- Garmin Connect (jam Garmin): "Menyesuaikan estimasi VO2 max dan Training Status saat suhu di atas 22 °C (aklimatisasi panas, hanya aktivitas GPS); tidak ada WBGT/heat index bawaan dan tidak ada keputusan jalan/batasi/batalkan untuk acara atau grup."
- Strava: "Menampilkan cuaca pada halaman aktivitas (pelanggan, data Weather Kit); tidak ada peringatan atau rekomendasi keselamatan panas untuk atlet, grup, maupun acara."

Catatan: klaim "tidak ada" berlaku sepanjang dokumentasi resmi yang dapat dibaca per 5 Des 2026.
