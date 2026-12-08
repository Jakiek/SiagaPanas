# Fitur pesaing selain Garmin/Strava (BMKG, OSHA-NIOSH Heat Safety Tool, AccuWeather)

Tanggal akses: 8 Des 2026

## Jawaban singkat
1. **Info BMKG: belum terverifikasi penuh.** Halaman resmi bmkg.go.id memberi 403 pada pengambilan otomatis, jadi isinya tidak terbaca. Dari judul hasil pencarian di bmkg.go.id: BMKG sedang menyiapkan peringatan dini panas ekstrem bersama PMI dan Palang Merah Amerika (berita BMKG, Jan 2026), dan buletin cuaca BMKG memuat imbauan umum untuk pekerja luar ruang. Tidak ditemukan produk indeks panas/heat index resmi BMKG yang sudah rilis, dan tidak ditemukan rekomendasi keputusan kegiatan. Klaim lama "hanya cuaca umum" sudah usang; ada peringatan suhu ekstrem dan sedang dikembangkan sistem peringatan dini panas.
2. **OSHA-NIOSH Heat Safety Tool: terverifikasi.** Ada indeks panas saat ini, level risiko, rekomendasi per level, prakiraan per jam, dan input manual suhu/kelembapan/lokasi. Tidak ditemukan jadwal, checklist, catatan insiden, atau laporan. Hanya heat index, bukan WBGT. Halaman CDC menyatakan aplikasi tidak menerima pembaruan.
3. **AccuWeather: terverifikasi.** Klaim "tanpa multi-lokasi" keliru: ada lokasi Favorit tersimpan (jumlah bergantung status login/langganan). RealFeel dan RealFeel Shade ada. Tidak ditemukan fitur keputusan kegiatan, checklist, atau laporan.

## 1. BMKG
Status: **belum terverifikasi** untuk isi halaman (403 pada WebFetch untuk bmkg.go.id/berita dan /siaran-pers).
- Berita BMKG (judul dari hasil pencarian, isi tidak terbaca): "BMKG Berkolaborasi dengan PMI dan Palang Merah Amerika Siapkan Peringatan Dini Panas Ekstrem untuk Perkuat Ketangguhan Masyarakat Perkotaan"
  https://www.bmkg.go.id/berita/bmkg-berkolaborasi-dengan-pmi-dan-palang-merah-amerika-siapkan-peringatan-dini-panas-ekstrem-untuk-perkuat-ketangguhan-masyarakat-perkotaan
  Ringkasan hasil pencarian (sekunder, belum diverifikasi): kolaborasi dimulai Jan 2026, uji coba Medan, Surabaya, Jakarta. Berarti pada judul resminya statusnya "siapkan", bukan produk rilis.
- Portal PIKACU BMKG (https://pikacu.bmkg.go.id/) punya kategori "Cuaca Ekstrem: Suhu Ekstrem"; menurut ringkasan pencarian ini portal pelaporan kejadian lampau, bukan peringatan. Belum dibuka langsung.
- Buletin sepekan BMKG (https://www.bmkg.go.id/cuaca/potensi-hujan-sepekan/prakiraan-cuaca-indonesia-sepekan-periode-20-26-oktober-2026-cuaca-panas-dan-kering-masih-berlangsung-peluang-hujan-tetap-ada-di-sejumlah-wilayah): memuat suhu maksimum dan imbauan umum (tabir surya, hidrasi) per ringkasan pencarian; belum dibaca langsung.
- Sekunder (tidak dipakai sebagai dasar): Mongabay 31 Jul 2026 (https://mongabay.co.id/2026/07/31/bumi-makin-panas-waspada-bencana-dan-penyakit/) menyebut BMKG mengembangkan indikator peringatan dini panas ekstrem dan belum meluncurkannya; RRI Jul 2026 menyebut sistem peringatan dini suhu panas di beberapa kota besar. Dua sumber ini saling berbeda (sedang dikembangkan vs sudah ada di beberapa kota); pemilik perlu memutuskan atau mengecek langsung di bmkg.go.id/infoBMKG.
- Tidak ditemukan: indeks panas/heat index resmi BMKG, rekomendasi kegiatan, fitur kelompok rentan, laporan. "Tidak ditemukan" bukan bukti mutlak.

## 2. OSHA-NIOSH Heat Safety Tool
Status: terverifikasi.
- CDC/NIOSH, https://www.cdc.gov/niosh/heat-stress/communication-resources/app.html
  - Kutipan: "An interactive, hourly forecast of heat index values, risk levels, and recommendations"
  - Kutipan: "Precautionary recommendations specific to heat index-associated risk levels"
  - Kutipan: "is not receiving updates at this time"
  - Fitur lain: ubah lokasi/suhu/kelembapan, gejala dan P3K penyakit panas, tips (aklimatisasi, hidrasi, istirahat). Jadwal, pencatatan, dan laporan: tidak disebut.
- OSHA, https://osha.gov/heat/heat-app
  - Kutipan: "provides only heat index (HI), not WBGT"
- App Store, https://apps.apple.com/app/id1239425102 (versi 3.7, 6 Jan 2025, pengembang CDC; catatan "Update to newest NOAA Weather API"). Perhatian: ada ketidaksesuaian dengan CDC soal status pembaruan (CDC: tidak diperbarui; App Store: rilis terakhir Jan 2025).
- Tidak ditemukan: jadwal kegiatan, checklist, catatan insiden, laporan institusi, profil peserta, keputusan normal/batasi/batalkan. Rekomendasi per level bersifat umum untuk pekerja luar ruang.

## 3. AccuWeather
Status: terverifikasi (halaman dukungan resmi, ringkasan dari WebFetch).
- https://support.accuweather.com/ (FAQ)
  - Kutipan: "You can save multiple favorites–the number depends on your login status and subscription level"
  - Kutipan: "RealFeel is an exclusive AccuWeather feature that accounts for more than a dozen atmospheric factors"
  - RealFeel Shade tersedia ("It factors in elements like wind, humidity, and sun angle").
- Tidak ditemukan: indeks panas bergaya heat index yang terpisah dari RealFeel, keputusan kegiatan, checklist, catatan insiden, laporan. Riwayat tidak dicek mendalam. Catatan: kutipan di atas berasal dari ringkasan alat pengambil halaman, bukan salinan verbatim yang dibaca langsung; angka batas "minimal 5 favorit" ada di ringkasan yang sama.

## Rumusan usulan kolom "Celah yang diisi SiagaPanas"
- Info BMKG: "Memberi cuaca, peringatan suhu ekstrem umum, dan imbauan umum; sistem peringatan dini panas masih dalam pengembangan/uji coba, dan tidak memberi keputusan kegiatan per profil peserta, jadwal jam aman, checklist, atau laporan."
- OSHA-NIOSH Heat Safety Tool: "Menampilkan heat index (bukan WBGT) per jam beserta level risiko dan rekomendasi umum untuk pekerja perorangan di AS; tanpa profil peserta, keputusan per kegiatan, checklist, catatan insiden, atau laporan institusi."
- Aplikasi cuaca umum (RealFeel/AccuWeather): "Menampilkan suhu terasa (RealFeel) dan lokasi favorit tersimpan; tidak ada keputusan kegiatan per profil peserta, checklist tindakan, catatan insiden, atau laporan."

Catatan: "multi-lokasi" harus dihapus dari klaim pesaing; ini justru bisa tidak lagi menjadi pembeda.
