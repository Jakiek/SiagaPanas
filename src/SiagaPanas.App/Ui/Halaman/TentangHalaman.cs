using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using SiagaPanas.App.Ui.Halaman.Dashboard;
using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Model;
using SiagaPanas.Core.Penilaian;

namespace SiagaPanas.App.Ui.Halaman;

/// <summary>
/// H7 Tentang: tujuan, metodologi heat index dan WBGT, ambang (dibaca dari data, bukan teks tetap),
/// aturan level efektif, sumber data + atribusi Open-Meteo (CC BY 4.0), referensi, dan disclaimer.
/// </summary>
public sealed class TentangHalaman : HalamanBasis
{
    private readonly Panel _gulir = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Transparent };
    private readonly FlowLayoutPanel _tumpukan = new()
    {
        FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Color.Transparent, Margin = Padding.Empty,
    };
    private readonly List<SeksiTeks> _seksi = [];
    private bool _sudahDibangun;

    public TentangHalaman(KonteksAplikasi konteks) : base(konteks)
    {
        _gulir.Controls.Add(_tumpukan);
        Badan.Controls.Add(_gulir);
        _gulir.Resize += (_, _) => AturLebar();
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override string Judul => "Tentang";

    public override async Task MuatAsync()
    {
        if (_sudahDibangun) return;

        IReadOnlyList<AmbangWbgt> ambang;
        string sumberAmbang;
        try
        {
            ambang = await Konteks.Db.Referensi.AmbangWbgtAsync();
            sumberAmbang = "tabel ambang_wbgt di database";
        }
        catch (Exception ex)
        {
            PencatatGalat.Catat("Tentang: ambang WBGT", ex);
            ambang = AmbangWbgtBawaan.Tabel;
            sumberAmbang = "tabel bawaan aplikasi (database tidak terjangkau)";
        }
        if (IsDisposed) return;

        Bangun(ambang, sumberAmbang);
        _sudahDibangun = true;
        AturLebar();
    }

    private void Bangun(IReadOnlyList<AmbangWbgt> ambang, string sumberAmbang)
    {
        _tumpukan.SuspendLayout();
        try
        {
            string versi = Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "1.0.0";

            var s = Seksi("SiagaPanas");
            s.Paragraf($"Versi {versi}. Perencana risiko panas ekstrem untuk sekolah, puskesmas, tempat kerja, dan penyelenggara olahraga atau kegiatan luar ruang.");
            s.Paragraf("Tema Climate Action: adaptasi terhadap bahaya iklim (SDG 13.1). Aplikasi membantu memutuskan kegiatan luar ruang (jalan, batasi, pindah, atau batalkan) dan mencatat respons serta dampaknya.");
            s.Paragraf("Dibuat oleh Naufal Dzaky (NIU 543697), Junior Project, Departemen Teknik Elektro dan Teknologi Informasi, Universitas Gadjah Mada.", sekunder: true);

            s = Seksi("Heat index (kegiatan umum dan Dashboard)");
            s.Paragraf("Suhu dan kelembapan per jam dari Open-Meteo diubah menjadi heat index (suhu yang terasa) dengan algoritma NOAA/NWS: rumus sederhana Steadman; jika hasilnya ≥ 80 °F dipakai regresi Rothfusz beserta dua koreksi (kelembapan < 13% dan > 85%).");
            var tabelHi = new TabelTeks("Level", "Heat index", "Arti (kategori NOAA)");
            tabelHi.TambahBaris(TabelTeks.SelLevel(LevelRisiko.Aman), TabelTeks.Sel("< 26,7 °C"), TabelTeks.Sel("Kondisi normal."));
            tabelHi.TambahBaris(TabelTeks.SelLevel(LevelRisiko.Waspada), TabelTeks.Sel("26,7–32,2 °C"), TabelTeks.Sel("Caution: kelelahan mungkin terjadi pada paparan lama dan aktivitas fisik."));
            tabelHi.TambahBaris(TabelTeks.SelLevel(LevelRisiko.SangatWaspada), TabelTeks.Sel("32,2–39,4 °C"), TabelTeks.Sel("Extreme caution: kram panas dan kelelahan panas mungkin terjadi."));
            tabelHi.TambahBaris(TabelTeks.SelLevel(LevelRisiko.Bahaya), TabelTeks.Sel("39,4–51,7 °C"), TabelTeks.Sel("Danger: kram dan kelelahan panas mungkin; heat stroke mungkin pada paparan lama."));
            tabelHi.TambahBaris(TabelTeks.SelLevel(LevelRisiko.BahayaEkstrem), TabelTeks.Sel("≥ 51,7 °C"), TabelTeks.Sel("Extreme danger: heat stroke sangat mungkin."));
            s.TambahTabel(tabelHi);
            s.Paragraf("BMKG dan Kemenkes belum menerbitkan kategori heat index resmi, sehingga dipakai kategori NOAA. apparent_temperature dari Open-Meteo hanya disimpan sebagai data pembanding, tidak dipakai untuk menentukan level.", sekunder: true);

            s = Seksi("WBGT (kegiatan olahraga)");
            s.Paragraf("Untuk kegiatan olahraga, risiko dinilai dengan perkiraan WBGT (wet bulb globe temperature), ukuran yang dipakai pedoman keselamatan olahraga.");
            s.Butir("Jam dengan sinar matahari langsung (radiasi langsung Open-Meteo ≥ 120 W/m², batas \"sunshine\" WMO, atau radiasi tidak diketahui): sWBGT Biro Meteorologi Australia, WBGT ≈ 0,567·T + 0,393·e + 3,94, dengan e = tekanan uap air (hPa).");
            s.Butir("Jam tanpa sinar matahari langsung (malam, pagi buta, mendung tebal): WBGT teduh 0,7·Tw + 0,3·T (rumus WBGT tanpa beban surya ISO 7243/NIOSH, suhu bola = suhu udara), dengan suhu bola basah Tw menurut Stull (2011).");
            s.Paragraf("Keterbatasan: kedua rumus mengabaikan angin dan memperkirakan radiasi secara kasar, sehingga hasilnya perkiraan konservatif, bukan pengganti alat ukur WBGT di lapangan.", sekunder: true);
            s.Paragraf($"Ambang aksi mengikuti ACSM 2023 Expert Consensus Statement, Tabel 7, Kategori wilayah 3 (iklim lembap subtropis/tropis). Nilai di bawah dibaca dari {sumberAmbang}; WBGT dibulatkan ke 1 desimal.");
            foreach (var profil in new[] { ProfilPeserta.BelumTerlatih, ProfilPeserta.Terlatih })
            {
                s.Paragraf(profil == ProfilPeserta.Terlatih ? "Peserta terlatih / sudah beraklimatisasi:" : "Peserta belum terlatih / belum beraklimatisasi:", tebal: true);
                var t = new TabelTeks("Level", "WBGT", "Aksi");
                foreach (var b in ambang.Where(a => a.Profil == profil).OrderBy(a => a.Level))
                {
                    string rentang = b.MaxC is double maks ? $"{b.MinC:0.0}–{maks:0.0} °C" : $"≥ {b.MinC:0.0} °C";
                    if (b.MinC == 0 && b.MaxC is double m0) rentang = $"≤ {m0:0.0} °C";
                    t.TambahBaris(TabelTeks.SelLevel(b.Level), TabelTeks.Sel(rentang), TabelTeks.Sel(b.AksiSingkat));
                }
                s.TambahTabel(t);
            }

            s = Seksi("Level efektif dan jam aman");
            s.Butir("Level naik satu tingkat (maksimal Bahaya Ekstrem) jika lokasi punya kelompok rentan (anak, lansia, ibu hamil, penyakit kronis, pekerja lapangan), atau kegiatan luar ruang berintensitas berat. Kenaikan hanya berlaku mulai level Waspada.");
            s.Butir("WHO dan CDC menyebut kelompok ini lebih berisiko saat panas. Besaran kenaikan satu tingkat adalah keputusan desain konservatif SiagaPanas, bukan aturan baku dari sumber mana pun.");
            s.Butir("Lapangan/rute olahraga tidak menambah level untuk kegiatan olahraga, karena ambang WBGT sudah dibedakan per profil peserta.");
            s.Butir("Kegiatan luar ruang bentrok jika ada jam berlevel Sangat Waspada atau lebih. \"Sarankan jam aman\" mencari jendela pertama sepanjang durasi kegiatan yang semua jamnya Aman/Waspada, pukul 05.00–21.00, sampai 7 hari ke depan.");
            s.Butir("Jika data prakiraan untuk sebagian jam kegiatan belum ada, hasil ditandai \"belum lengkap\" (tidak dianggap aman).");

            s = Seksi("Sumber data");
            s.Tautan("Weather data by Open-Meteo.com (CC BY 4.0). Prakiraan per jam, kondisi saat ini, dan geocoding tanpa API key.",
                ("Open-Meteo.com", "https://open-meteo.com/"), ("CC BY 4.0", "https://creativecommons.org/licenses/by/4.0/"));
            s.Paragraf("Aksi rekomendasi di checklist bersumber dari CDC, OSHA/NIOSH, ACSM, dan Kemenkes (lihat kolom sumber pada tooltip checklist).", sekunder: true);

            s = Seksi("Referensi");
            s.Tautan("NOAA/NWS Weather Prediction Center: The Heat Index Equation.", ("The Heat Index Equation", "https://www.wpc.ncep.noaa.gov/html/heatindex_equation.shtml"));
            s.Tautan("NWS: Heat Index chart dan kategori risiko.", ("Heat Index", "https://www.weather.gov/safety/heat-index"));
            s.Tautan("Roberts WO dkk. (2023). ACSM Expert Consensus Statement on Exertional Heat Illness. Current Sports Medicine Reports 22(4):134–149. doi:10.1249/JSR.0000000000001058.",
                ("doi:10.1249/JSR.0000000000001058", "https://doi.org/10.1249/JSR.0000000000001058"));
            s.Tautan("Bureau of Meteorology (Australia): About the WBGT and Apparent Temperature indices.", ("About the WBGT", "https://www.bom.gov.au/info/thermal_stress/"));
            s.Tautan("WHO Europe: Heatwaves (kelompok rentan).", ("Heatwaves", "https://www.who.int/europe/health-topics/heatwaves"));
            s.Tautan("CDC: Heat and Health, Risk Factors.", ("Risk Factors", "https://www.cdc.gov/heat-health/risk-factors/index.html"));
            s.Paragraf("Stull R. (2011). Wet-Bulb Temperature from Relative Humidity and Air Temperature. J. Appl. Meteor. Climatol. 50:2267–2269.");
            s.Paragraf("NIOSH (2016). Criteria for a Recommended Standard: Occupational Exposure to Heat and Hot Environments (Publikasi 2016-106).");

            s = Seksi("Disclaimer");
            s.Paragraf("SiagaPanas adalah alat bantu perencanaan. Hasilnya bukan pengganti peringatan resmi BMKG, penilaian tenaga kesehatan, atau pengukuran WBGT dengan alat. Utamakan kondisi nyata di lapangan dan keluhan peserta.");
        }
        finally
        {
            _tumpukan.ResumeLayout(true);
        }
    }

    private SeksiTeks Seksi(string judul)
    {
        var s = new SeksiTeks(judul, BukaTautan) { Margin = new Padding(0, 0, 0, 12) };
        _seksi.Add(s);
        _tumpukan.Controls.Add(s);
        return s;
    }

    private void AturLebar()
    {
        int lebar = Math.Max(480, _gulir.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8);
        _tumpukan.SuspendLayout();
        foreach (var s in _seksi) s.AturLebar(lebar);
        _tumpukan.ResumeLayout(true);
    }

    private void BukaTautan(string url)
    {
        if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return;
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            PencatatGalat.Catat("Buka tautan", ex);
            TampilkanPeringatan("Tautan tidak dapat dibuka. Salin alamatnya: " + url);
        }
    }
}
