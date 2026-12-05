using SiagaPanas.Core.Model;
using SiagaPanas.Core.Penilaian;

namespace SiagaPanas.Tests;

public class MetodeHeatIndexTests
{
    // Batas NOAA (°C), batas bawah inklusif: tepat di bawah, tepat di, tepat di atas.
    [Theory]
    [InlineData(-5, LevelRisiko.Aman)]
    [InlineData(26.6999, LevelRisiko.Aman)]
    [InlineData(26.7, LevelRisiko.Waspada)]
    [InlineData(26.7001, LevelRisiko.Waspada)]
    [InlineData(32.1999, LevelRisiko.Waspada)]
    [InlineData(32.2, LevelRisiko.SangatWaspada)]
    [InlineData(32.2001, LevelRisiko.SangatWaspada)]
    [InlineData(39.3999, LevelRisiko.SangatWaspada)]
    [InlineData(39.4, LevelRisiko.Bahaya)]
    [InlineData(39.4001, LevelRisiko.Bahaya)]
    [InlineData(51.6999, LevelRisiko.Bahaya)]
    [InlineData(51.7, LevelRisiko.BahayaEkstrem)]
    [InlineData(51.7001, LevelRisiko.BahayaEkstrem)]
    [InlineData(80, LevelRisiko.BahayaEkstrem)]
    public void LevelDasar_BatasNoaa(double hiC, LevelRisiko harapan) =>
        Assert.Equal(harapan, MetodeHeatIndex.LevelDasar(hiC));

    // (suhu, RH) → heat index °C → level; nilai HI dihitung tangan dari rumus NWS.
    [Theory]
    [InlineData(25, 50, LevelRisiko.Aman)]          // HI ≈ 24,9
    [InlineData(28, 70, LevelRisiko.Waspada)]       // HI ≈ 30,7
    [InlineData(30, 70, LevelRisiko.SangatWaspada)] // HI ≈ 35,0
    [InlineData(33, 70, LevelRisiko.Bahaya)]        // HI ≈ 43,5
    [InlineData(36, 70, LevelRisiko.BahayaEkstrem)] // HI ≈ 54,2
    public void Nilai_LevelDasarDariCuaca(double suhu, double rh, LevelRisiko harapan)
    {
        var hasil = new MetodeHeatIndex().Nilai(DataUji.Cuaca(DataUji.Jam(10), suhu, rh), DataUji.BuatLokasi(), null);
        Assert.Equal(harapan, hasil.LevelDasar);
        Assert.Equal(harapan, hasil.LevelEfektif);
        Assert.Equal(JenisMetode.HeatIndex, hasil.Metode);
        Assert.Equal(DataUji.Jam(10), hasil.Waktu);
    }
}

public class MetodeWbgtTests
{
    private static MetodeWbgt Bawaan() => new(AmbangWbgtBawaan.Tabel);

    // Batas tercetak ACSM 2023 Tabel 7 Kategori 3 (docs/riset/wbgt-acsm-2023.md). WBGT dibulatkan 1 desimal (AwayFromZero),
    // lalu min ≤ v ≤ max: tepat di bawah, tepat di, dan tepat di atas setiap batas (termasuk nilai tengah-celah 0,05).
    public static TheoryData<double, int> TepiBelumTerlatih => new()
    {
        { -3, 0 }, { 0, 0 }, { 18.3, 0 }, { 18.34, 0 }, { 18.35, 1 }, { 18.4, 1 },
        { 25.6, 1 }, { 25.64, 1 }, { 25.65, 2 }, { 25.7, 2 }, { 25.74, 2 },
        { 27.8, 2 }, { 27.84, 2 }, { 27.85, 3 }, { 27.9, 3 }, { 27.94, 3 },
        { 30.0, 3 }, { 30.04, 3 }, { 30.05, 4 }, { 30.1, 4 }, { 30.2, 4 }, { 45, 4 },
    };

    public static TheoryData<double, int> TepiTerlatih => new()
    {
        { -3, 0 }, { 0, 0 }, { 25.6, 0 }, { 25.64, 0 }, { 25.65, 1 }, { 25.7, 1 }, { 25.74, 1 },
        { 27.8, 1 }, { 27.84, 1 }, { 27.85, 2 }, { 27.9, 2 }, { 27.94, 2 },
        { 30.0, 2 }, { 30.04, 2 }, { 30.05, 3 }, { 30.1, 3 },
        { 32.2, 3 }, { 32.24, 3 }, { 32.25, 4 }, { 32.3, 4 }, { 32.4, 4 }, { 50, 4 },
    };

    [Theory]
    [MemberData(nameof(TepiBelumTerlatih))]
    public void Batas_BelumTerlatih(double wbgt, int level) =>
        Assert.Equal((LevelRisiko)level, Bawaan().CariAmbang(ProfilPeserta.BelumTerlatih, wbgt).Level);

    [Theory]
    [MemberData(nameof(TepiTerlatih))]
    public void Batas_Terlatih(double wbgt, int level) =>
        Assert.Equal((LevelRisiko)level, Bawaan().CariAmbang(ProfilPeserta.Terlatih, wbgt).Level);

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void CariAmbang_TidakHingga_Ditolak(double wbgt) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Bawaan().CariAmbang(ProfilPeserta.Terlatih, wbgt));

    [Fact]
    public void ProfilBenarBenarBerbeda_27C_BelumTerlatihLevel2_TerlatihLevel1()
    {
        var m = Bawaan();
        Assert.Equal(LevelRisiko.SangatWaspada, m.CariAmbang(ProfilPeserta.BelumTerlatih, 27.0).Level);
        Assert.Equal(LevelRisiko.Waspada, m.CariAmbang(ProfilPeserta.Terlatih, 27.0).Level);
        // Dan lewat Nilai(): suhu/RH dengan sWBGT ≈ 27,0 °C (T = 27,8 °C, RH = 50 % → 27,02).
        var lokasi = DataUji.BuatLokasi(JenisLokasi.Olahraga);
        var cuaca = DataUji.Cuaca(DataUji.Jam(9), 27.8, 50);
        double wbgt = SiagaPanas.Core.Kalkulasi.KalkulatorWbgt.HitungC(27.8, 50);
        Assert.InRange(wbgt, 26.95, 27.05);
        var belum = DataUji.BuatKegiatan(DataUji.Jam(9), DataUji.Jam(10), olahraga: JenisOlahraga.Lari, profil: ProfilPeserta.BelumTerlatih);
        var terlatih = DataUji.BuatKegiatan(DataUji.Jam(9), DataUji.Jam(10), olahraga: JenisOlahraga.Lari, profil: ProfilPeserta.Terlatih);
        Assert.Equal(LevelRisiko.SangatWaspada, m.Nilai(cuaca, lokasi, belum).LevelDasar);
        Assert.Equal(LevelRisiko.Waspada, m.Nilai(cuaca, lokasi, terlatih).LevelDasar);
    }

    [Fact]
    public void ProfilKosong_DiperlakukanBelumTerlatih()
    {
        var m = new MetodeWbgt(TabelDuaProfil(terlatihBatas: 40.0, belumBatas: 22.0));
        var lokasi = DataUji.BuatLokasi(JenisLokasi.Olahraga);
        // 25°C/50% → WBGT ≈ 24,3: Aman untuk Terlatih (batas 40), Waspada untuk BelumTerlatih (batas 22).
        var cuaca = DataUji.Cuaca(DataUji.Jam(9), 25, 50);
        var tanpaProfil = DataUji.BuatKegiatan(DataUji.Jam(9), DataUji.Jam(10), olahraga: JenisOlahraga.Lari, profil: null);
        var terlatih = DataUji.BuatKegiatan(DataUji.Jam(9), DataUji.Jam(10), olahraga: JenisOlahraga.Lari, profil: ProfilPeserta.Terlatih);
        Assert.Equal(LevelRisiko.Waspada, m.Nilai(cuaca, lokasi, tanpaProfil).LevelDasar);
        Assert.Equal(LevelRisiko.Aman, m.Nilai(cuaca, lokasi, terlatih).LevelDasar);
        Assert.Equal(LevelRisiko.Waspada, m.Nilai(cuaca, lokasi, null).LevelDasar);
    }

    [Theory]
    [InlineData(30, 0, 20.95, LevelRisiko.Waspada)]     // belum terlatih: 20,95 ∈ 18,4–25,6
    [InlineData(28, 60, 28.70, LevelRisiko.Bahaya)]     // 28,70 ∈ 27,9–30,0
    [InlineData(30, 70, 32.58, LevelRisiko.BahayaEkstrem)] // 32,58 ≥ 30,1
    [InlineData(10, 50, 12.02, LevelRisiko.Aman)]       // ≤ 18,3
    public void Nilai_WbgtDanLevelDariCuaca_BelumTerlatih(double suhu, double rh, double wbgt, LevelRisiko harapan)
    {
        var kegiatan = DataUji.BuatKegiatan(DataUji.Jam(9), DataUji.Jam(10), olahraga: JenisOlahraga.Lari);
        var hasil = Bawaan().Nilai(DataUji.Cuaca(DataUji.Jam(9), suhu, rh), DataUji.BuatLokasi(JenisLokasi.Olahraga), kegiatan);
        Assert.Equal(wbgt, hasil.NilaiC, 1);
        Assert.Equal(harapan, hasil.LevelDasar);
        Assert.Equal(JenisMetode.Wbgt, hasil.Metode);
        Assert.False(string.IsNullOrWhiteSpace(hasil.AksiSingkat));
    }

    [Fact]
    public void TabelBawaan_SamaDenganSeedSql()
    {
        // Sepuluh baris persis seperti database/seed.sql (INSERT INTO ambang_wbgt).
        (ProfilPeserta, int, double, double?, string)[] seed =
        [
            (ProfilPeserta.BelumTerlatih, 0, 0.0, 18.3, "Normal"),
            (ProfilPeserta.BelumTerlatih, 1, 18.4, 25.6, "Tambah istirahat, pantau cairan, kurangi durasi total"),
            (ProfilPeserta.BelumTerlatih, 2, 25.7, 27.8, "Tambah istirahat, kurangi intensitas dan durasi"),
            (ProfilPeserta.BelumTerlatih, 3, 27.9, 30.0, "Istirahat:kerja 1:1, batasi latihan intens"),
            (ProfilPeserta.BelumTerlatih, 4, 30.1, null, "Batalkan atau hentikan latihan/kompetisi"),
            (ProfilPeserta.Terlatih, 0, 0.0, 25.6, "Normal; pantau cairan, batasi perlengkapan pelindung"),
            (ProfilPeserta.Terlatih, 1, 25.7, 27.8, "Normal; tambah istirahat (min. 3x/jam @4 menit)"),
            (ProfilPeserta.Terlatih, 2, 27.9, 30.0, "Tambah istirahat (min. 4x @4 menit), durasi <2 jam"),
            (ProfilPeserta.Terlatih, 3, 30.1, 32.2, "Maks. 1 jam, tanpa latihan kondisi, istirahat 20 menit"),
            (ProfilPeserta.Terlatih, 4, 32.3, null, "Batalkan"),
        ];
        Assert.Equal(10, AmbangWbgtBawaan.Tabel.Count);
        Assert.Equal(seed.Select(x => new AmbangWbgt(x.Item1, (LevelRisiko)x.Item2, x.Item3, x.Item4, x.Item5)), AmbangWbgtBawaan.Tabel);
        _ = new MetodeWbgt(AmbangWbgtBawaan.Tabel); // valid, tidak melempar
    }

    [Fact]
    public void TabelBawaan_SeedSqlYangSebenarnya_Cocok()
    {
        // Membaca database/seed.sql langsung agar tabel bawaan tidak menyimpang dari seed.
        string? dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "database", "seed.sql"))) dir = Path.GetDirectoryName(dir);
        if (dir is null) return; // dijalankan di luar pohon repo: lewati
        string sql = File.ReadAllText(Path.Combine(dir, "database", "seed.sql"));
        var cocok = System.Text.RegularExpressions.Regex.Matches(sql,
            @"\('(terlatih|belum_terlatih)',\s*(\d),\s*([\d.]+),\s*([\d.]+|NULL),\s*'([^']*)'\)");
        Assert.Equal(10, cocok.Count);
        var dariSeed = cocok.Select(m => new AmbangWbgt(
            SiagaPanas.Core.Model.KodeDb.DariDb<ProfilPeserta>(m.Groups[1].Value), (LevelRisiko)int.Parse(m.Groups[2].Value),
            double.Parse(m.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture),
            m.Groups[4].Value == "NULL" ? null : double.Parse(m.Groups[4].Value, System.Globalization.CultureInfo.InvariantCulture),
            m.Groups[5].Value)).ToList();
        Assert.Equal(dariSeed, AmbangWbgtBawaan.Tabel);
    }

    // --- validasi tabel ---

    [Fact]
    public void Tabel_Celah_Ditolak()
    {
        var tabel = TabelDuaProfil(30, 27).ToList();
        int i = tabel.FindIndex(a => a.Profil == ProfilPeserta.Terlatih && a.Level == LevelRisiko.Waspada);
        tabel[i] = tabel[i] with { MinC = tabel[i].MinC + 0.5 };
        Assert.Throws<ArgumentException>(() => new MetodeWbgt(tabel));
    }

    [Fact]
    public void Tabel_TumpangTindih_Ditolak()
    {
        var tabel = TabelDuaProfil(30, 27).ToList();
        int i = tabel.FindIndex(a => a.Profil == ProfilPeserta.BelumTerlatih && a.Level == LevelRisiko.Waspada);
        tabel[i] = tabel[i] with { MinC = tabel[i].MinC - 0.1 };
        Assert.Throws<ArgumentException>(() => new MetodeWbgt(tabel));
    }

    [Fact]
    public void Tabel_BatasEksklusifGayaLama_Ditolak()
    {
        // MinC berikutnya = MaxC sebelumnya (tanpa +0,1) bukan lagi kontrak.
        var tabel = TabelDuaProfil(30, 27).Select(a => a.Level == LevelRisiko.Waspada ? a with { MinC = a.MinC - 0.1 } : a).ToList();
        Assert.Throws<ArgumentException>(() => new MetodeWbgt(tabel));
    }

    [Fact]
    public void Tabel_TidakMulaiDariNol_Ditolak()
    {
        var tabel = TabelDuaProfil(30, 27).Select(a => a.Level == LevelRisiko.Aman ? a with { MinC = 5 } : a).ToList();
        Assert.Throws<ArgumentException>(() => new MetodeWbgt(tabel));
        var negatif = TabelDuaProfil(30, 27).Select(a => a.Level == LevelRisiko.Aman ? a with { MinC = -1 } : a).ToList();
        Assert.Throws<ArgumentException>(() => new MetodeWbgt(negatif));
    }

    [Fact]
    public void Tabel_BarisTerakhirBerbatasAtas_Ditolak()
    {
        var tabel = TabelDuaProfil(30, 27).Select(a => a.Level == LevelRisiko.BahayaEkstrem ? a with { MaxC = 80 } : a).ToList();
        Assert.Throws<ArgumentException>(() => new MetodeWbgt(tabel));
    }

    [Fact]
    public void Tabel_ProfilHilang_Ditolak()
    {
        var tabel = TabelDuaProfil(30, 27).Where(a => a.Profil == ProfilPeserta.Terlatih).ToList();
        Assert.Throws<ArgumentException>(() => new MetodeWbgt(tabel));
    }

    [Fact]
    public void Tabel_Kosong_Ditolak() => Assert.Throws<ArgumentException>(() => new MetodeWbgt([]));

    [Fact]
    public void Tabel_LevelHilangAtauGanda_Ditolak()
    {
        var kurang = TabelDuaProfil(30, 27).Where(a => !(a.Profil == ProfilPeserta.Terlatih && a.Level == LevelRisiko.Bahaya)).ToList();
        Assert.Throws<ArgumentException>(() => new MetodeWbgt(kurang));
        var ganda = TabelDuaProfil(30, 27).ToList();
        ganda.Add(ganda.First(a => a.Profil == ProfilPeserta.Terlatih && a.Level == LevelRisiko.Waspada));
        Assert.Throws<ArgumentException>(() => new MetodeWbgt(ganda));
    }

    [Fact]
    public void Tabel_LevelTidakUrutDenganMinC_Ditolak()
    {
        // Level 1 dan 2 bertukar rentang: tidak bersambung menurut urutan level.
        var tabel = TabelDuaProfil(30, 27).Select(a => a.Profil == ProfilPeserta.Terlatih && a.Level == LevelRisiko.Waspada
            ? a with { Level = LevelRisiko.SangatWaspada }
            : a.Profil == ProfilPeserta.Terlatih && a.Level == LevelRisiko.SangatWaspada ? a with { Level = LevelRisiko.Waspada } : a).ToList();
        Assert.Throws<ArgumentException>(() => new MetodeWbgt(tabel));
    }

    [Fact]
    public void Tabel_NaNAtauInfinity_Ditolak()
    {
        var nan = TabelDuaProfil(30, 27).Select(a => a.Level == LevelRisiko.Waspada ? a with { MaxC = double.NaN } : a).ToList();
        Assert.Throws<ArgumentException>(() => new MetodeWbgt(nan));
        var tak = TabelDuaProfil(30, 27).Select(a => a.Level == LevelRisiko.Aman ? a with { MinC = double.NegativeInfinity } : a).ToList();
        Assert.Throws<ArgumentException>(() => new MetodeWbgt(tak));
    }

    [Fact]
    public void Tabel_MaxDiBawahMin_Ditolak()
    {
        var tabel = TabelDuaProfil(30, 27).Select(a => a.Level == LevelRisiko.Waspada ? a with { MaxC = a.MinC - 1 } : a).ToList();
        Assert.Throws<ArgumentException>(() => new MetodeWbgt(tabel));
    }

    [Fact]
    public void Tabel_UrutanInputAcak_TetapValid()
    {
        var acak = TabelDuaProfil(30, 27).AsEnumerable().Reverse().ToList();
        var m = new MetodeWbgt(acak);
        Assert.Equal(LevelRisiko.BahayaEkstrem, m.CariAmbang(ProfilPeserta.Terlatih, 100).Level);
    }

    /// <summary>Tabel uji 5 pita per profil, batas resolusi 0,1: Aman 0..b, lalu tiap pita +3, pita terakhir terbuka.</summary>
    private static List<AmbangWbgt> TabelDuaProfil(double terlatihBatas, double belumBatas)
    {
        var hasil = new List<AmbangWbgt>();
        foreach (var (profil, b) in new[] { (ProfilPeserta.Terlatih, terlatihBatas), (ProfilPeserta.BelumTerlatih, belumBatas) })
        {
            double R(double x) => Math.Round(x, 1, MidpointRounding.AwayFromZero);
            hasil.Add(new(profil, LevelRisiko.Aman, 0, b, "a"));
            hasil.Add(new(profil, LevelRisiko.Waspada, R(b + 0.1), b + 3, "b"));
            hasil.Add(new(profil, LevelRisiko.SangatWaspada, R(b + 3.1), b + 6, "c"));
            hasil.Add(new(profil, LevelRisiko.Bahaya, R(b + 6.1), b + 9, "d"));
            hasil.Add(new(profil, LevelRisiko.BahayaEkstrem, R(b + 9.1), null, "e"));
        }
        return hasil;
    }
}

public class AturanLevelTests
{
    private static readonly Kegiatan BeratLuar = DataUji.BuatKegiatan(DataUji.Jam(9), DataUji.Jam(11), true, Intensitas.Berat);
    private static readonly Kegiatan BeratDalam = DataUji.BuatKegiatan(DataUji.Jam(9), DataUji.Jam(11), false, Intensitas.Berat);
    private static readonly Kegiatan SedangLuar = DataUji.BuatKegiatan(DataUji.Jam(9), DataUji.Jam(11), true, Intensitas.Sedang);
    private static readonly Kegiatan OlahragaBeratLuar =
        DataUji.BuatKegiatan(DataUji.Jam(9), DataUji.Jam(11), true, Intensitas.Berat, JenisOlahraga.SepakBola);

    [Theory]
    [InlineData(LevelRisiko.Waspada, LevelRisiko.SangatWaspada)]
    [InlineData(LevelRisiko.SangatWaspada, LevelRisiko.Bahaya)]
    [InlineData(LevelRisiko.Bahaya, LevelRisiko.BahayaEkstrem)]
    public void KelompokRentan_MenaikkanSatuLevel(LevelRisiko dasar, LevelRisiko harapan) =>
        Assert.Equal(harapan, AturanLevel.Efektif(dasar, DataUji.BuatLokasi(JenisLokasi.Sekolah, 20), null));

    [Fact]
    public void KelompokRentan_JumlahNol_TidakMenaikkan()
    {
        var l = DataUji.BuatLokasi();
        l.AturKelompokRentan([new KelompokRentan(KategoriRentan.Anak, 0)]);
        Assert.False(l.PunyaKelompokRentan);
        Assert.Equal(LevelRisiko.Waspada, AturanLevel.Efektif(LevelRisiko.Waspada, l, null));
    }

    [Fact]
    public void KegiatanBeratLuarRuang_MenaikkanSatuLevel() =>
        Assert.Equal(LevelRisiko.SangatWaspada, AturanLevel.Efektif(LevelRisiko.Waspada, DataUji.BuatLokasi(JenisLokasi.TempatKerja), BeratLuar));

    [Fact]
    public void KegiatanBeratDalamRuangAtauSedang_TidakMenaikkan()
    {
        var l = DataUji.BuatLokasi(JenisLokasi.TempatKerja);
        Assert.Equal(LevelRisiko.Waspada, AturanLevel.Efektif(LevelRisiko.Waspada, l, BeratDalam));
        Assert.Equal(LevelRisiko.Waspada, AturanLevel.Efektif(LevelRisiko.Waspada, l, SedangLuar));
    }

    [Fact]
    public void RentanDanBeratBersamaan_HanyaSatuLevel() =>
        Assert.Equal(LevelRisiko.SangatWaspada, AturanLevel.Efektif(LevelRisiko.Waspada, DataUji.BuatLokasi(JenisLokasi.Sekolah, 5), BeratLuar));

    [Theory]
    [InlineData(LevelRisiko.Bahaya)]
    [InlineData(LevelRisiko.BahayaEkstrem)]
    public void DiBatasEmpat_TidakLebih(LevelRisiko dasar)
    {
        var hasil = AturanLevel.Efektif(dasar, DataUji.BuatLokasi(JenisLokasi.Sekolah, 5), BeratLuar);
        Assert.True(hasil <= LevelRisiko.BahayaEkstrem);
        Assert.Equal(LevelRisiko.BahayaEkstrem, hasil);
    }

    [Fact]
    public void DasarAman_TidakDinaikkan()
    {
        var l = DataUji.BuatLokasi(JenisLokasi.Sekolah, 50);
        Assert.Equal(LevelRisiko.Aman, AturanLevel.Efektif(LevelRisiko.Aman, l, BeratLuar));
    }

    [Fact]
    public void LokasiOlahraga_KegiatanOlahraga_TidakHitungGanda()
    {
        var l = DataUji.BuatLokasi(JenisLokasi.Olahraga, 30);
        Assert.Equal(0, l.PenyesuaianLevel(OlahragaBeratLuar));
        Assert.Equal(LevelRisiko.Waspada, AturanLevel.Efektif(LevelRisiko.Waspada, l, OlahragaBeratLuar));
    }

    [Fact]
    public void LokasiOlahraga_KegiatanBukanOlahraga_MemakaiAturanDasar()
    {
        var l = DataUji.BuatLokasi(JenisLokasi.Olahraga);
        Assert.Equal(1, l.PenyesuaianLevel(BeratLuar));
        Assert.Equal(0, l.PenyesuaianLevel(SedangLuar));
        Assert.Equal(1, DataUji.BuatLokasi(JenisLokasi.Olahraga, 3).PenyesuaianLevel(null));
    }

    [Fact]
    public void LokasiBukanOlahraga_KegiatanOlahraga_TetapDinaikkanOlehRentan()
    {
        var sekolah = DataUji.BuatLokasi(JenisLokasi.Sekolah, 100);
        Assert.Equal(1, sekolah.PenyesuaianLevel(OlahragaBeratLuar));
    }

    [Fact]
    public void TanpaKegiatanDanTanpaRentan_NolPenyesuaian()
    {
        foreach (var jenis in Enum.GetValues<JenisLokasi>())
            Assert.Equal(0, DataUji.BuatLokasi(jenis).PenyesuaianLevel(null));
    }

    [Fact]
    public void Terpadu_MetodeHeatIndexMemakaiLevelEfektif()
    {
        // 30°C/70% → HI ≈ 35,0 (Sangat Waspada); sekolah dengan anak → Bahaya.
        var hasil = new MetodeHeatIndex().Nilai(DataUji.Cuaca(DataUji.Jam(10), 30, 70), DataUji.BuatLokasi(JenisLokasi.Sekolah, 10), null);
        Assert.Equal(LevelRisiko.SangatWaspada, hasil.LevelDasar);
        Assert.Equal(LevelRisiko.Bahaya, hasil.LevelEfektif);
    }

    [Fact]
    public void Terpadu_DasarAmanTetapAmanMeskiRentan()
    {
        var hasil = new MetodeHeatIndex().Nilai(DataUji.Cuaca(DataUji.Jam(10), 25, 50), DataUji.BuatLokasi(JenisLokasi.Sekolah, 10), null);
        Assert.Equal(LevelRisiko.Aman, hasil.LevelEfektif);
    }
}

public class PemilihMetodeDanPenilaiTests
{
    private static PemilihMetode Pemilih() => new(new MetodeHeatIndex(), new MetodeWbgt(AmbangWbgtBawaan.Tabel));

    [Fact]
    public void Untuk_KegiatanOlahraga_Wbgt() =>
        Assert.Equal(JenisMetode.Wbgt,
            Pemilih().Untuk(DataUji.BuatKegiatan(DataUji.Jam(9), DataUji.Jam(10), olahraga: JenisOlahraga.Lari)).Jenis);

    [Fact]
    public void Untuk_KegiatanUmumAtauNull_HeatIndex()
    {
        Assert.Equal(JenisMetode.HeatIndex, Pemilih().Untuk(DataUji.BuatKegiatan(DataUji.Jam(9), DataUji.Jam(10))).Jenis);
        Assert.Equal(JenisMetode.HeatIndex, Pemilih().Untuk(null).Jenis);
    }

    [Fact]
    public void NilaiSemua_SatuHasilPerPembacaan_UrutanTerjaga()
    {
        var penilai = PenilaiRisiko.Bawaan();
        var data = DataUji.Rentang(8, 12);
        var hasil = penilai.NilaiSemua(data, DataUji.BuatLokasi(), null);
        Assert.Equal(data.Select(d => d.Waktu), hasil.Select(h => h.Waktu));
        Assert.All(hasil, h => Assert.Equal(JenisMetode.HeatIndex, h.Metode));
    }

    [Fact]
    public void NilaiSemua_Olahraga_MemakaiWbgt()
    {
        var kegiatan = DataUji.BuatKegiatan(DataUji.Jam(8), DataUji.Jam(10), olahraga: JenisOlahraga.Lari);
        var hasil = PenilaiRisiko.Bawaan().NilaiSemua(DataUji.Rentang(8, 10), DataUji.BuatLokasi(JenisLokasi.Olahraga), kegiatan);
        Assert.Equal(2, hasil.Count);
        Assert.All(hasil, h => Assert.Equal(JenisMetode.Wbgt, h.Metode));
    }

    [Fact]
    public void NilaiSemua_Kosong_ListKosong() =>
        Assert.Empty(PenilaiRisiko.Bawaan().NilaiSemua([], DataUji.BuatLokasi(), null));
}
