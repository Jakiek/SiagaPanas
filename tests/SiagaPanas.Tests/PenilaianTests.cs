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

    // Tabel bawaan (placeholder NSCA): batas 27,8 / 30,0 / 32,2, MinC inklusif.
    [Theory]
    [InlineData(ProfilPeserta.Terlatih)]
    [InlineData(ProfilPeserta.BelumTerlatih)]
    public void BatasLevel_PerProfil(ProfilPeserta profil)
    {
        var m = Bawaan();
        (double wbgt, LevelRisiko level)[] kasus =
        [
            (-3, LevelRisiko.Aman), (0, LevelRisiko.Aman), (27.7999, LevelRisiko.Aman),
            (27.8, LevelRisiko.Waspada), (27.8001, LevelRisiko.Waspada), (29.9999, LevelRisiko.Waspada),
            (30.0, LevelRisiko.SangatWaspada), (30.0001, LevelRisiko.SangatWaspada), (32.1999, LevelRisiko.SangatWaspada),
            (32.2, LevelRisiko.Bahaya), (32.2001, LevelRisiko.Bahaya), (45, LevelRisiko.Bahaya),
        ];
        foreach (var (wbgt, level) in kasus)
            Assert.Equal(level, m.CariAmbang(profil, wbgt).Level);
    }

    [Fact]
    public void ProfilBerbedaMemakaiAmbangMasingMasing()
    {
        // Tabel uji: Terlatih lebih longgar (batas Waspada 30), BelumTerlatih 27.
        var tabel = TabelDuaProfil(terlatihBatas: 30.0, belumBatas: 27.0);
        var m = new MetodeWbgt(tabel);
        Assert.Equal(LevelRisiko.Aman, m.CariAmbang(ProfilPeserta.Terlatih, 28).Level);
        Assert.Equal(LevelRisiko.Waspada, m.CariAmbang(ProfilPeserta.BelumTerlatih, 28).Level);
    }

    [Fact]
    public void ProfilKosong_DiperlakukanBelumTerlatih()
    {
        var m = new MetodeWbgt(TabelDuaProfil(terlatihBatas: 40.0, belumBatas: 22.0));
        var lokasi = DataUji.BuatLokasi(JenisLokasi.Olahraga);
        // 25°C/50% → WBGT ≈ 24,3: Aman untuk Terlatih, Waspada untuk BelumTerlatih.
        var cuaca = DataUji.Cuaca(DataUji.Jam(9), 25, 50);
        var tanpaProfil = DataUji.BuatKegiatan(DataUji.Jam(9), DataUji.Jam(10), olahraga: JenisOlahraga.Lari, profil: null);
        var terlatih = DataUji.BuatKegiatan(DataUji.Jam(9), DataUji.Jam(10), olahraga: JenisOlahraga.Lari, profil: ProfilPeserta.Terlatih);
        Assert.Equal(LevelRisiko.Waspada, m.Nilai(cuaca, lokasi, tanpaProfil).LevelDasar);
        Assert.Equal(LevelRisiko.Aman, m.Nilai(cuaca, lokasi, terlatih).LevelDasar);
        Assert.Equal(LevelRisiko.Waspada, m.Nilai(cuaca, lokasi, null).LevelDasar);
    }

    [Theory]
    [InlineData(30, 0, 20.95, LevelRisiko.Aman)]
    [InlineData(28, 60, 28.70, LevelRisiko.Waspada)]
    [InlineData(30, 70, 32.58, LevelRisiko.Bahaya)]
    public void Nilai_WbgtDanLevelDariCuaca(double suhu, double rh, double wbgt, LevelRisiko harapan)
    {
        var kegiatan = DataUji.BuatKegiatan(DataUji.Jam(9), DataUji.Jam(10), olahraga: JenisOlahraga.Lari);
        var hasil = Bawaan().Nilai(DataUji.Cuaca(DataUji.Jam(9), suhu, rh), DataUji.BuatLokasi(JenisLokasi.Olahraga), kegiatan);
        Assert.Equal(wbgt, hasil.NilaiC, 2);
        Assert.Equal(harapan, hasil.LevelDasar);
        Assert.Equal(JenisMetode.Wbgt, hasil.Metode);
        Assert.False(string.IsNullOrWhiteSpace(hasil.AksiSingkat));
    }

    [Fact]
    public void TabelBawaan_Valid_DanSelaluMenutup()
    {
        Assert.Equal(8, AmbangWbgtBawaan.Tabel.Count);
        _ = new MetodeWbgt(AmbangWbgtBawaan.Tabel); // tidak melempar
    }

    // --- validasi tabel ---

    [Fact]
    public void Tabel_Celah_Ditolak()
    {
        var tabel = TabelDuaProfil(30, 27).ToList();
        int i = tabel.FindIndex(a => a.Profil == ProfilPeserta.Terlatih && a.Level == LevelRisiko.Waspada);
        tabel[i] = tabel[i] with { MinC = tabel[i].MinC + 0.5 }; // celah antara Aman.MaxC dan Waspada.MinC
        Assert.Throws<ArgumentException>(() => new MetodeWbgt(tabel));
    }

    [Fact]
    public void Tabel_TumpangTindih_Ditolak()
    {
        var tabel = TabelDuaProfil(30, 27).ToList();
        int i = tabel.FindIndex(a => a.Profil == ProfilPeserta.BelumTerlatih && a.Level == LevelRisiko.Waspada);
        tabel[i] = tabel[i] with { MinC = tabel[i].MinC - 0.5 };
        Assert.Throws<ArgumentException>(() => new MetodeWbgt(tabel));
    }

    [Fact]
    public void Tabel_TidakMulaiDariNol_Ditolak()
    {
        var tabel = TabelDuaProfil(30, 27).Select(a => a.Level == LevelRisiko.Aman ? a with { MinC = 5 } : a).ToList();
        Assert.Throws<ArgumentException>(() => new MetodeWbgt(tabel));
    }

    [Fact]
    public void Tabel_BarisTerakhirBerbatasAtas_Ditolak()
    {
        var tabel = TabelDuaProfil(30, 27).Select(a => a.Level == LevelRisiko.Bahaya ? a with { MaxC = 50 } : a).ToList();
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
    public void Tabel_UrutanInputAcak_TetapValid()
    {
        var acak = TabelDuaProfil(30, 27).AsEnumerable().Reverse().ToList();
        var m = new MetodeWbgt(acak);
        Assert.Equal(LevelRisiko.Bahaya, m.CariAmbang(ProfilPeserta.Terlatih, 100).Level);
    }

    /// <summary>Tabel uji 4 pita per profil: Aman [0,b), Waspada [b,b+3), SangatWaspada [b+3,b+6), Bahaya [b+6,∞).</summary>
    private static List<AmbangWbgt> TabelDuaProfil(double terlatihBatas, double belumBatas)
    {
        var hasil = new List<AmbangWbgt>();
        foreach (var (profil, b) in new[] { (ProfilPeserta.Terlatih, terlatihBatas), (ProfilPeserta.BelumTerlatih, belumBatas) })
        {
            hasil.Add(new(profil, LevelRisiko.Aman, 0, b, "a"));
            hasil.Add(new(profil, LevelRisiko.Waspada, b, b + 3, "b"));
            hasil.Add(new(profil, LevelRisiko.SangatWaspada, b + 3, b + 6, "c"));
            hasil.Add(new(profil, LevelRisiko.Bahaya, b + 6, null, "d"));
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
