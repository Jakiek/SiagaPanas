# WBGT ACSM 2023 (ambang aktivitas olahraga)

Tanggal akses: 5 Des 2026

## Jawaban singkat
Tabel WBGT ada di **Tabel 7** (hlm. 145) pada ACSM Expert Consensus Statement on Exertional Heat Illness (Roberts dkk., *Current Sports Medicine Reports* 22(4):134-149, April 2023, DOI 10.1249/JSR.0000000000001058). Judul tabel: "WBGT levels for modification or cancellation of workouts or sports competition for healthy adult athletes." Tabel punya 3 kategori wilayah (Kategori 3 = tenggara/barat daya AS, iklim lembap subtropis dan gurun panas) dan 3 kolom tindakan: aktivitas kontinu untuk atlet sangat bugar dan teraklimatisasi penuh, serta latihan/aktivitas tidak kontinu untuk (a) teraklimatisasi, bugar, risiko rendah dan (b) belum teraklimatisasi, tidak bugar, risiko tinggi. Catatan kaki c tabel: "Outside the United States, humid subtropical and hot desert climates best fit in category 3". Indonesia tropis lembap, jadi dipakai **Kategori 3**.

**Status: terverifikasi** terhadap salinan PDF artikel asli (6 halaman cetak di arsip khsaa.org lewat Wayback; tabel dibaca dari gambar halaman dan teks PDF, keduanya cocok). Situs ACSM dan LWW memblokir akses otomatis (HTTP 403), jadi tabel tidak dibandingkan langsung dengan halaman penerbit.

## Sumber
- PDF (salinan artikel asli): https://khsaa.org/common_documents/Sports%20Medicine/EHIPositionStatement//B-ACSM%20EHI%20Consensus%20Statement%202023.pdf (dibuka lewat https://web.archive.org/web/2024/ + URL itu)
- Halaman resmi ACSM (403 saat diakses): https://rebrandx.acsm.org/education-resources/pronouncements-scientific-communications/official-statements/acsm-expert-consensus-statement-exertional-heat-illness
- Kutipan (Tabel 7, baris >32.3): "Extremely high risk. Cancel exercise."
- Kutipan (Tabel 7, kolom teraklimatisasi, 30.1-32.2): "Limit exercise time to ≤1 h, no conditioning activities"

## Peringatan
1. Ada corrigendum dan surat tanggapan (Casa dkk., 2023) terkait proses peer review dan satu anggota penulis yang menyatakan tidak setuju. Perubahan pada Tabel 7 akibat corrigendum **tidak diperiksa**. Cek versi final di situs jurnal sebelum rilis.
2. Tabel berlaku untuk atlet dewasa sehat berpakaian short, kaos, sepatu (catatan kaki b); tidak memperhitungkan seragam/perlengkapan pelindung.
3. Kategori wilayah 3 dipilih berdasarkan catatan kaki c. Ini keputusan pemetaan, bukan angka khusus Indonesia.
4. Celah desimal: tabel mencetak "30.1 to 32.2" lalu ">32.3". Nilai 32.3 tepat dan 32.25 jatuh di luar keduanya. Usulan: bulatkan WBGT ke 1 desimal, lalu perlakukan **≥32.3 sebagai batalkan** (konservatif).
5. Hasil sWBGT (rumus BoM) adalah perkiraan, bukan WBGT terukur (lihat `swbgt-bom.md`).

## Tabel asli, Kategori 3 (WBGT °C)
| Rentang Kat.3 | Aktivitas kontinu (sangat bugar, akl. penuh) | Belum akl./tidak bugar/risiko tinggi | Akl./bugar/risiko rendah |
|---|---|---|---|
| ≤10.0 | Generally safe; EHS can occur with individual factors | Normal activity | Normal activity |
| 10.1-18.3 | Generally safe; EHS can occur in not acclimatized/risk factors | Normal activity | Normal activity |
| 18.4-22.2 | Generally safe; risk begins to rise, monitor high-risk | Increased risk. Increase rest/work ratio. Monitor fluid intake. | Normal activity |
| 22.3-25.6 | Risk for all active individuals is increased | Moderate risk. Increase rest/work ratio and decrease total duration. | Normal activity. Monitor fluid intake. Limit protective equipment. |
| 25.7-27.8 | Risk for unfit, nonacclimatized is high | Moderate high risk. Increase rest:work ratio; decrease intensity and total duration. | Normal activity. Increase rest breaks. Monitor fluid. Minimal 3 rest breaks/jam, masing-masing minimal 4 menit. |
| 27.9-30.0 | Very high risk. Cancel exercise or competition. | Very high risk. Rest:work 1:1, decrease intensity and total duration. Limit intense exercise. | Increase rest:work ratio, decrease total duration (<2 h). Minimal 4 rest breaks, masing-masing minimal 4 menit. |
| 30.1-32.2 | (sel kosong/tergabung dengan baris di atas) | Very high risk. Cancel or stop practice and competition. | Limit exercise time ≤1 h, no conditioning, 20 menit istirahat terdistribusi. |
| >32.3 | (kosong) | Extremely high risk. Cancel exercise. | Extremely high risk. Cancel exercise. |

(Kategori 2 dan 1 memakai ambang lebih rendah, mis. baris pembatalan >31.0 dan >29.0.)

## Seed `ambang_wbgt` (Kategori 3; 5 level)
Pemetaan level (keputusan desain proyek): baris-baris tabel digabung menurut tindakan yang sama, per profil:
- Level 0 = Normal; 1 = Waspada (tambah istirahat/pantau cairan); 2 = Sangat Waspada (kurangi intensitas/durasi); 3 = Bahaya (batasi keras); 4 = Batalkan.
- `terlatih` = kolom "Acclimatized, fit, low-risk" (latihan/aktivitas tidak kontinu). `belum_terlatih` = kolom "Nonacclimatized, unfit, high-risk".
- Konvensi: `wbgt_min_c` inklusif, `wbgt_max_c` sebagaimana tercetak (NULL = tak terbatas); cari dengan WBGT dibulatkan 1 desimal, baris ≥ min berikutnya menang.

| profil | level | wbgt_min_c | wbgt_max_c | aksi_singkat |
|---|---|---|---|---|
| belum_terlatih | 0 | NULL | 18.3 | Normal |
| belum_terlatih | 1 | 18.4 | 25.6 | Tambah rasio istirahat:kerja, pantau cairan, kurangi durasi total |
| belum_terlatih | 2 | 25.7 | 27.8 | Tambah istirahat, kurangi intensitas dan durasi, tanpa perlengkapan pelindung |
| belum_terlatih | 3 | 27.9 | 30.0 | Rasio istirahat:kerja 1:1, batasi latihan intens (kolom kontinu: batalkan) |
| belum_terlatih | 4 | 30.1 | NULL | Batalkan atau hentikan latihan/kompetisi |
| terlatih | 0 | NULL | 25.6 | Normal; pantau cairan, batasi perlengkapan pelindung |
| terlatih | 1 | 25.7 | 27.8 | Normal; tambah istirahat, minimal 3 istirahat/jam @4 menit |
| terlatih | 2 | 27.9 | 30.0 | Tambah istirahat, durasi <2 jam, minimal 4 istirahat @4 menit |
| terlatih | 3 | 30.1 | 32.2 | Maks 1 jam, tanpa latihan kondisi, 20 menit istirahat total |
| terlatih | 4 | 32.3 | NULL | Batalkan (tabel mencetak ">32.3") |

Catatan: untuk `belum_terlatih`, level 4 digabung dari dua baris (30.1-32.2 dan >32.3) karena tindakannya sama (batalkan). Baris 18.4-22.2 dan 22.3-25.6 digabung ke level 1 untuk menyisakan 5 level. Kolom "aktivitas kontinu" (lomba lari dsb., hanya untuk atlet akl. ≥12 minggu) tidak dimasukkan ke seed; tampilkan sebagai catatan bila perlu.

## Sumber sekunder (pembanding, bukan dasar seed)
Artikel "Updated ACSM Heat Index Chart" (sportsdestinations.com/management/health/acsm-heat-safety-guidelines-38034) mengonfirmasi bahwa bagan 2023 membagi 3 kategori wilayah dan membedakan peserta akl. vs belum akl.; konversi °F-nya cocok dengan Kategori 3 di atas (mis. 82.22-86 °F = 27.9-30.0 °C).
