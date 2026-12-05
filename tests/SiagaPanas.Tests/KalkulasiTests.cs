using SiagaPanas.Core.Kalkulasi;
using SiagaPanas.Core.Model;
namespace SiagaPanas.Tests;

public class KalkulasiTests
{
    // Nilai acuan dari rumus NWS: 90°F & 50% → ~95°F (35,0°C); 80°F & 40% → ~80°F
    [Theory]
    [InlineData(32.22, 50, 35.0)]
    [InlineData(26.67, 40, 26.9)]
    public void HeatIndex_SesuaiAcuan(double t, double rh, double harapan) =>
        Assert.InRange(KalkulatorHeatIndex.HitungC(t, rh), harapan - 0.7, harapan + 0.7);

    [Theory]
    [InlineData(26.6, LevelRisiko.Aman)]
    [InlineData(26.7, LevelRisiko.Waspada)]
    [InlineData(39.4, LevelRisiko.Bahaya)]
    [InlineData(55, LevelRisiko.BahayaEkstrem)]
    public void Level_BatasAmbang(double hi, LevelRisiko harapan) => Assert.Equal(harapan, PenilaiRisiko.LevelDasar(hi));

    [Fact]
    public void KelompokRentan_MenaikkanLevel()
    {
        var s = new Sekolah("SD", new Koordinat(-7.8, 110.4)) { PunyaKelompokRentan = true };
        var n = PenilaiRisiko.Nilai(new(DateTime.Today, 33, 60, null), s);
        Assert.Equal((int)n.LevelDasar + 1, (int)n.LevelEfektif);
    }

    [Fact]
    public void JamAman_DitemukanAtauNull()
    {
        var d = DateTime.Today;
        var data = Enumerable.Range(6, 10).Select(h => new PenilaianRisiko(d.AddHours(h), 0, 0,
            h is >= 9 and <= 14 ? LevelRisiko.Bahaya : LevelRisiko.Waspada)).ToList();
        Assert.Equal(d.AddHours(15), PenilaiRisiko.JamAmanTerdekat(data, d.AddHours(10), 1));
        Assert.Null(PenilaiRisiko.JamAmanTerdekat(data, d.AddHours(10), 3));
    }

    [Fact]
    public void Koordinat_TidakValid_Ditolak() => Assert.Throws<ArgumentOutOfRangeException>(() => new Koordinat(100, 0));
}
