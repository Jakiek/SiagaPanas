using SiagaPanas.Core.Kalkulasi;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Tests;

public class KoordinatTests
{
    [Theory]
    [InlineData(-90, -180)]
    [InlineData(90, 180)]
    [InlineData(0, 0)]
    [InlineData(-7.8, 110.4)]
    public void Valid_Diterima(double lat, double lon)
    {
        var k = new Koordinat(lat, lon);
        Assert.Equal(lat, k.Lat);
        Assert.Equal(lon, k.Lon);
    }

    [Theory]
    [InlineData(90.0001, 0)]
    [InlineData(-90.0001, 0)]
    [InlineData(0, 180.0001)]
    [InlineData(0, -180.0001)]
    [InlineData(double.NaN, 0)]
    [InlineData(0, double.NaN)]
    public void TidakValid_Ditolak(double lat, double lon) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Koordinat(lat, lon));

    [Fact]
    public void Record_SamaNilai_Sama() => Assert.Equal(new Koordinat(1, 2), new Koordinat(1, 2));
}

public class KalkulatorHeatIndexTests
{
    // [placeholder: nilai acuan tabel NWS dari docs/riset/heat-index-nws.md belum ada.]
    // Sementara memakai dua nilai pembulatan dari rancangan/prototipe; toleransi ±1°F karena grafik NWS dibulatkan.
    [Theory]
    [InlineData(90, 50, 95)]
    [InlineData(80, 40, 80)]
    public void HitungF_SesuaiAcuanNws(double tF, double rh, double harapanF) =>
        Assert.InRange(KalkulatorHeatIndex.HitungF(tF, rh), harapanF - 1, harapanF + 1);

    [Fact]
    public void HitungC_KonversiDariF()
    {
        double f = KalkulatorHeatIndex.HitungF(90, 50);
        double c = KalkulatorHeatIndex.HitungC((90 - 32) * 5.0 / 9, 50);
        Assert.Equal((f - 32) * 5 / 9, c, 6);
        Assert.InRange(c, 34.4, 35.6); // ~95°F = 35°C
    }

    [Fact]
    public void RumusSederhana_SuhuSejuk()
    {
        // 70°F, 50%: 0,5 × (70 + 61 + 2×1,2 + 50×0,094) = 0,5 × (70+61+2,4+4,7) = 69,05; rata-rata < 80 → tanpa Rothfusz.
        Assert.Equal(69.05, KalkulatorHeatIndex.HitungF(70, 50), 6);
    }

    [Fact]
    public void RumusSederhana_TepatDiBawahPeralihan()
    {
        // 80°F, 40%: sederhana = 79,58; rata-rata dengan 80 = 79,79 < 80 → tetap rumus sederhana.
        Assert.Equal(79.58, KalkulatorHeatIndex.HitungF(80, 40), 6);
    }

    // Rothfusz murni (tanpa penyesuaian), ditulis ulang di sini agar penyesuaian bisa diukur sebagai selisih.
    private static double Rothfusz(double t, double rh) =>
        -42.379 + 2.04901523 * t + 10.14333127 * rh - 0.22475541 * t * rh - 0.00683783 * t * t
        - 0.05481717 * rh * rh + 0.00122874 * t * t * rh + 0.00085282 * t * rh * rh - 0.00000199 * t * t * rh * rh;

    [Fact]
    public void Rothfusz_TanpaPenyesuaian_DiTengahRentang() =>
        Assert.Equal(Rothfusz(90, 50), KalkulatorHeatIndex.HitungF(90, 50), 9);

    [Fact]
    public void Penyesuaian_KelembapanRendah_MengurangiNilai()
    {
        // 95°F, 10%: ((13−10)/4) × √((17−|95−95|)/17) = 0,75 × 1 = 0,75 dikurangkan.
        Assert.Equal(Rothfusz(95, 10) - 0.75, KalkulatorHeatIndex.HitungF(95, 10), 9);
        // 81°F, 5%: (8/4) × √((17−14)/17) = 2 × 0,42008 = 0,84017 dikurangkan.
        Assert.Equal(Rothfusz(81, 5) - 2 * Math.Sqrt(3.0 / 17), KalkulatorHeatIndex.HitungF(81, 5), 9);
    }

    [Fact]
    public void Penyesuaian_KelembapanRendah_TidakBerlakuDiLuarSyarat()
    {
        // RH tepat 13: tidak < 13 → tanpa penyesuaian.
        Assert.Equal(Rothfusz(95, 13), KalkulatorHeatIndex.HitungF(95, 13), 9);
    }

    [Fact]
    public void Penyesuaian_KelembapanTinggi_MenambahNilai()
    {
        // 85°F, 90%: ((90−85)/10) × ((87−85)/5) = 0,5 × 0,4 = 0,2 ditambahkan.
        Assert.Equal(Rothfusz(85, 90) + 0.2, KalkulatorHeatIndex.HitungF(85, 90), 9);
    }

    [Fact]
    public void Penyesuaian_KelembapanTinggi_TidakBerlakuDiLuarSyarat()
    {
        // RH tepat 85 → tidak > 85; T 88°F di luar 80–87 → tidak ada penambahan.
        Assert.Equal(Rothfusz(85, 85), KalkulatorHeatIndex.HitungF(85, 85), 9);
        Assert.Equal(Rothfusz(88, 90), KalkulatorHeatIndex.HitungF(88, 90), 9);
    }

    [Fact]
    public void Monoton_NaikSeiringKelembapan()
    {
        double sebelumnya = double.MinValue;
        for (int rh = 20; rh <= 100; rh += 10)
        {
            double hi = KalkulatorHeatIndex.HitungC(33, rh);
            Assert.True(hi > sebelumnya, $"RH {rh}");
            sebelumnya = hi;
        }
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(100.1)]
    [InlineData(double.NaN)]
    public void KelembapanDiLuarRentang_Ditolak(double rh)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => KalkulatorHeatIndex.HitungC(30, rh));
        Assert.Throws<ArgumentOutOfRangeException>(() => KalkulatorHeatIndex.HitungF(86, rh));
    }

    [Fact]
    public void KelembapanBatas_0Dan100_Diterima()
    {
        Assert.True(double.IsFinite(KalkulatorHeatIndex.HitungC(30, 0)));
        Assert.True(double.IsFinite(KalkulatorHeatIndex.HitungC(30, 100)));
    }
}

public class KalkulatorWbgtTests
{
    // Hitungan tangan: RH 0 → e = 0, WBGT = 0,567 × 30 + 3,94 = 17,01 + 3,94 = 20,95.
    [Fact]
    public void RhNol_HanyaSukuSuhu() => Assert.Equal(20.95, KalkulatorWbgt.HitungC(30, 0), 9);

    // T = 0°C, RH 100%: e = 6,105 (exp(0)=1) → WBGT = 0,393 × 6,105 + 3,94 = 2,399265 + 3,94 = 6,339265.
    [Fact]
    public void SuhuNol_Rh100() => Assert.Equal(6.339265, KalkulatorWbgt.HitungC(0, 100), 9);

    [Fact]
    public void TekananUap_Suhu0_Rh100() => Assert.Equal(6.105, KalkulatorWbgt.TekananUapHpa(0, 100), 9);

    // 30°C, 70%: e = 0,7 × 6,105 × exp(17,27×30/267,7) = 4,2735 × 6,92693 = 29,6010 hPa;
    // WBGT = 17,01 + 0,393 × 29,6010 + 3,94 = 32,5832.
    [Fact]
    public void Contoh_30C_70Persen()
    {
        Assert.Equal(29.6010, KalkulatorWbgt.TekananUapHpa(30, 70), 3);
        Assert.Equal(32.5832, KalkulatorWbgt.HitungC(30, 70), 3);
    }

    // 35°C, 60%: e = 0,6 × 6,105 × exp(17,27×35/272,7) = 3,663 × 9,1757 = 33,610 hPa; WBGT = 19,845 + 13,209 + 3,94 = 36,994.
    [Fact]
    public void Contoh_35C_60Persen() => Assert.Equal(36.994, KalkulatorWbgt.HitungC(35, 60), 2);

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(double.NaN)]
    public void KelembapanDiLuarRentang_Ditolak(double rh) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => KalkulatorWbgt.HitungC(30, rh));
}
