# Aksi rekomendasi per jenis lokasi dan level

Tanggal akses: 5 Des 2026

## Jawaban singkat
48 baris siap seed untuk `aksi_rekomendasi` (4 jenis lokasi × 4 level × 3-4 butir). Setiap butir diparafrase ke Bahasa Indonesia dari satu sumber primer yang dibuka saat riset. **Status: terverifikasi per butir** (tiap butir mendukung tindakannya). Penetapan butir ke level 1-4 adalah **penilaian peneliti**; tidak ada sumber yang memetakan tindakan ini ke kategori SiagaPanas. WHO/Europe heat-health action plan (edisi 2008) hanya terbaca ringkasannya, tanpa brief sektor sekolah/fasilitas kesehatan yang bisa dikutip; butir sekolah dan puskesmas karenanya bersandar pada CDC dan Kemenkes, bukan pada WHO Europe.

## Kode sumber (semua diakses 5 Des 2026)
| Kode | Sumber | URL | Kutipan pendek |
|---|---|---|---|
| KMK | Kemenkes, "Berikut Tips Menghadapi Cuaca Panas Tak Biasa" (25 Apr 2023) | https://www.kemkes.go.id/id/berikut-tips-menghadapi-cuaca-panas-tak-biasa | "Sebisa mungkin berteduh diantara jam 11 pagi – 3 siang" |
| WHO | WHO, Heat and health (fact sheet) | https://www.who.int/news-room/fact-sheets/detail/climate-change-heat-and-health | "Drink water regularly" |
| OSHA | OSHA, Heat - Water. Rest. Shade | https://www.osha.gov/heat-exposure/water-rest-shade | "In hot conditions, skipping breaks is not safe!" |
| NIOSH | CDC/NIOSH, Workplace Recommendations, Heat Stress | https://www.cdc.gov/niosh/heat-stress/recommendations/index.html | "Gradually increase workers' times in hot conditions over 7 to 14 days." |
| NWS | NWS, Heat Forecast Tools (daftar langkah OSHA: acclimatize, shade, schedule earlier/later, work/rest, limit strenuous work, relief workers) | https://www.weather.gov/safety/heat-index | "Use relief workers when needed" |
| CDCY | CDC, Youth Acclimatization (Ages 6-13) | https://www.cdc.gov/nceh/hsb/extreme/Heat_Illness/page2178.html | "Modify or cancel the activity if the WBGT is greater than 82°F." |
| CDCH | CDC, HeatRisk Levels (panduan HeatRisk untuk klinisi) | https://www.cdc.gov/heat-health/hcp/clinical-guidance/how-to-use-the-heatrisk-tool-and-air-quality-index.html | "Consider moving outdoor activities to a cooler day, if possible." |
| CDC5 | CDC, Five Steps to help your patients stay safe on hot days | https://www.cdc.gov/heat-health/media/pdfs/2025/09/Five-Heat-Steps-factsheet-508.pdf | "Use fans only if indoor temperatures are less than 90°F." |
| CDCM | CDC, Heat and Medications - Guidance for Clinicians (18 Sep 2025) | https://www.cdc.gov/heat-health/hcp/clinical-guidance/heat-and-medications-guidance-for-clinicians.html | (ringkas: diuretik dan beberapa obat tekanan darah menaikkan risiko panas) |
| ACSM | ACSM Expert Consensus Statement 2023, Tabel 7 dan abstrak | lihat `wbgt-acsm-2023.md` | "Exertional heat stroke is a true medical emergency" |
| PMK | Permenaker No. 5 Tahun 2018 (NAB ISBB, lewat pedoman teknis Kemnaker) | https://www.its.ac.id/burb/wp-content/uploads/sites/106/2023/07/Pedoman-Permenaker-No.5-Th.-2018-13072018-ttg-penerapan-K3-lingkungan-kerja.pdf (salinan pedoman); peraturan: https://peraturan.go.id/files/bn567-2018.pdf | "Nilai Ambang Batas Iklim Kerja Indeks Suhu Basah dan Bola (ISBB)" |

Pemetaan level: 1 = Waspada, 2 = Sangat Waspada, 3 = Bahaya, 4 = Bahaya Ekstrem. Sebagai analogi, CDC HeatRisk Orange/Red/Magenta = level 2/3/4 untuk butir fasilitas kesehatan.

## Seed
| jenis_lokasi | level | urutan | teks | sumber |
|---|---|---|---|---|
| sekolah | 1 | 1 | Sediakan air minum dan ingatkan siswa minum teratur, tanpa menunggu haus. | KMK, WHO |
| sekolah | 1 | 2 | Jadwalkan kegiatan luar ruang di pagi atau sore; hindari paparan langsung sekitar pukul 11.00-15.00. | KMK, CDCH |
| sekolah | 1 | 3 | Anjurkan siswa memakai topi dan pakaian ringan yang longgar. | KMK |
| sekolah | 2 | 1 | Perpendek olahraga dan upacara luar ruang; tambah jeda istirahat di tempat teduh. | CDCY |
| sekolah | 2 | 2 | Beri kesempatan minum minimal tiap 15-30 menit selama kegiatan, walau siswa belum haus. | CDCY |
| sekolah | 2 | 3 | Pantau siswa yang rentan (anak kecil, penyakit kronis) dan periksa kondisinya berkala. | WHO, CDC5 |
| sekolah | 3 | 1 | Pindahkan atau tunda kegiatan luar ruang ke hari atau jam yang lebih sejuk. | CDCH |
| sekolah | 3 | 2 | Tetap jalankan kegiatan hanya di ruang teduh dan berventilasi, dengan istirahat lebih sering. | CDCY |
| sekolah | 3 | 3 | Siapkan prosedur menanggapi gejala sakit akibat panas (pusing, lemas, mual) dan tunjuk petugas. | NIOSH |
| sekolah | 4 | 1 | Batalkan kegiatan fisik di luar ruang; ubah ke kegiatan dalam ruang. | CDCY, ACSM |
| sekolah | 4 | 2 | Pastikan semua siswa berada di ruang sejuk dengan air minum tersedia. | WHO |
| sekolah | 4 | 3 | Segera tangani siswa bergejala heat stroke sebagai kegawatdaruratan dan hubungi layanan kesehatan. | ACSM, CDC5 |
| puskesmas | 1 | 1 | Ingatkan pasien dan pengunjung untuk minum cukup dan berteduh. | KMK |
| puskesmas | 1 | 2 | Identifikasi pasien lansia, penyakit kronis, dan ibu hamil yang berisiko lebih tinggi. | CDC5, WHO |
| puskesmas | 1 | 3 | Pastikan ruang tunggu teduh dan berventilasi. | WHO |
| puskesmas | 2 | 1 | Sediakan ruang tunggu yang sejuk; beberapa jam di tempat sejuk menurunkan risiko panas. | WHO, CDC5 |
| puskesmas | 2 | 2 | Edukasi pasien membedakan gejala heat exhaustion dan heat stroke. | CDC5, KMK |
| puskesmas | 2 | 3 | Tinjau obat pasien (misalnya diuretik, obat tekanan darah) yang menambah risiko panas. | CDCM |
| puskesmas | 2 | 4 | Pakai kipas hanya jika suhu ruang di bawah sekitar 32 °C (90 °F); di atas itu kipas dapat menaikkan suhu tubuh. | CDC5 |
| puskesmas | 3 | 1 | Antisipasi kenaikan kunjungan dan kasus akibat panas; siapkan staf dan perlengkapan. | CDCH |
| puskesmas | 3 | 2 | Prioritaskan dan hubungi berkala pasien rentan yang tinggal sendiri. | WHO |
| puskesmas | 3 | 3 | Siapkan protokol pendinginan dan penanganan darurat gejala heat stroke. | CDC5 |
| puskesmas | 4 | 1 | Siapkan layanan untuk lonjakan kunjungan yang sangat mungkin terjadi. | CDCH |
| puskesmas | 4 | 2 | Rujuk segera pasien dengan gejala heat stroke ke fasilitas gawat darurat. | CDC5, ACSM |
| puskesmas | 4 | 3 | Periksa kondisi lansia dan warga rentan di wilayah kerja secara aktif. | WHO |
| tempat_kerja | 1 | 1 | Sediakan air minum yang sejuk; pekerja minum teratur tanpa menunggu haus. | OSHA |
| tempat_kerja | 1 | 2 | Izinkan istirahat dan minum bila pekerja merasa tidak nyaman karena panas. | NIOSH |
| tempat_kerja | 1 | 3 | Jadwalkan pekerjaan berat di jam yang lebih sejuk (pagi atau sore). | NWS |
| tempat_kerja | 2 | 1 | Wajibkan jeda istirahat; semakin tinggi tekanan panas, semakin sering dan panjang jedanya. | OSHA |
| tempat_kerja | 2 | 2 | Sediakan area teduh atau sejuk untuk istirahat. | OSHA |
| tempat_kerja | 2 | 3 | Aklimatisasi pekerja baru: naikkan waktu di panas bertahap selama 7-14 hari. | NIOSH |
| tempat_kerja | 2 | 4 | Bandingkan ISBB (WBGT) lokasi dengan NAB iklim kerja Permenaker 5/2018 (mis. 31,0 °C beban ringan pada siklus kerja 75-100%). | PMK |
| tempat_kerja | 3 | 1 | Batasi pekerjaan fisik berat dan gunakan pekerja pengganti bila perlu. | NWS |
| tempat_kerja | 3 | 2 | Terapkan jadwal kerja-istirahat yang ketat; jangan lewati jeda. | OSHA |
| tempat_kerja | 3 | 3 | Beri minuman elektrolit untuk pekerjaan lebih dari dua jam. | OSHA |
| tempat_kerja | 3 | 4 | Terapkan sistem rekan (buddy) dan prosedur tanggap gejala sakit akibat panas. | NIOSH |
| tempat_kerja | 4 | 1 | Hentikan atau tunda pekerjaan fisik berat di luar ruang; geser ke jam yang lebih sejuk. | NWS |
| tempat_kerja | 4 | 2 | Pindahkan istirahat ke ruang sejuk atau ber-AC yang jauh dari sumber panas. | OSHA |
| tempat_kerja | 4 | 3 | Pekerja saling mengawasi; hubungi bantuan darurat bila muncul gejala heat stroke. | NIOSH |
| olahraga | 1 | 1 | Minum teratur sebelum, saat, dan sesudah latihan. | KMK, CDCY |
| olahraga | 1 | 2 | Pakai pakaian ringan, longgar, berwarna terang, dan topi. | KMK |
| olahraga | 1 | 3 | Aktivitas normal; pantau asupan cairan dan batasi perlengkapan pelindung. | ACSM |
| olahraga | 2 | 1 | Tambah jeda istirahat; peserta teraklimatisasi minimal 3 jeda per jam masing-masing 4 menit. | ACSM |
| olahraga | 2 | 2 | Peserta belum terlatih: perbesar rasio istirahat:kerja, kurangi intensitas dan durasi total. | ACSM |
| olahraga | 2 | 3 | Minum tiap 15-30 menit selama aktivitas. | CDCY |
| olahraga | 3 | 1 | Peserta belum terlatih: rasio istirahat:kerja 1:1 dan batasi latihan intens. | ACSM |
| olahraga | 3 | 2 | Peserta terlatih: batasi total aktivitas (kurang dari 2 jam; maks 1 jam pada WBGT 30,1-32,2 °C), tanpa latihan kondisi. | ACSM |
| olahraga | 3 | 3 | Awasi ketat peserta berisiko; hentikan bila tampak gejala awal. | ACSM |
| olahraga | 4 | 1 | Batalkan atau hentikan latihan dan pertandingan luar ruang. | ACSM |
| olahraga | 4 | 2 | Alihkan ke dalam ruang atau hari dan jam yang lebih sejuk. | CDCH |
| olahraga | 4 | 3 | Perlakukan heat stroke sebagai kegawatdaruratan: dinginkan dan segera panggil bantuan medis. | ACSM |

## Catatan
- Angka "31,0 °C beban ringan siklus 75-100%" diambil dari Tabel 1 pedoman teknis Kemnaker untuk Permenaker 5/2018 (salinan di its.ac.id, bukan situs Kemnaker). Teks peraturan resmi (BN 567/2018) tidak diekstrak habis; angka lampiran perlu dicek pada PDF resmi bila dikutip di laporan.
- Butir ACSM "teraklimatisasi/belum terlatih" mengacu pada Tabel 7 Kategori 3 (lihat `wbgt-acsm-2023.md`).
- Butir "kipas di bawah 90 °F" berasal dari panduan CDC untuk pasien di AS; konversi 90 °F = 32,2 °C.
