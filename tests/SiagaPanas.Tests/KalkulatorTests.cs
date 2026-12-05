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
    // 8 nilai acuan bagan resmi NWS (docs/riset/heat-index-nws.md, "8 nilai acuan bagan NWS"). Bagan membulatkan ke bilangan
    // bulat °F, jadi toleransi ±1 °F. Baris 1 memakai rumus sederhana, baris 6 memakai penyesuaian RH > 85 %.
    [Theory]
    [InlineData(80, 40, 80)]
    [InlineData(86, 50, 88)]
    [InlineData(90, 60, 100)]
    [InlineData(96, 50, 108)]
    [InlineData(100, 40, 109)]
    [InlineData(86, 90, 105)]
    [InlineData(90, 100, 132)]
    [InlineData(96, 65, 121)]
    public void HitungF_SesuaiBaganNws(double tF, double rh, double harapanF) =>
        Assert.InRange(KalkulatorHeatIndex.HitungF(tF, rh), harapanF - 1, harapanF + 1);

    // Contoh teks resmi NWS Amarillo (heat-index-nws.md): 100 °F/55 % = 124 °F, 100 °F/15 % = 96 °F.
    [Theory]
    [InlineData(100, 55, 124)]
    [InlineData(100, 15, 96)]
    public void HitungF_SesuaiContohTeksNws(double tF, double rh, double harapanF) =>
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

    // Rothfusz di tengah rentang (tanpa penyesuaian) divalidasi oleh nilai bagan NWS di atas, bukan oleh salinan rumusnya.
    // Nilai regresi 2 desimal dari docs/riset/heat-index-nws.md: 90 °F/60 % = 99,68; 96 °F/50 % = 107,64; 100 °F/40 % = 109,26.
    [Theory]
    [InlineData(90, 60, 99.68)]
    [InlineData(96, 50, 107.64)]
    [InlineData(100, 40, 109.26)]
    public void Rothfusz_NilaiRegresiDariRiset(double tF, double rh, double harapan) =>
        Assert.Equal(harapan, KalkulatorHeatIndex.HitungF(tF, rh), 2);

    [Fact]
    public void Penyesuaian_KelembapanRendah_MengurangiNilai()
    {
        // 95°F, 10%: ((13−10)/4) × √((17−|95−95|)/17) = 0,75 × 1 = 0,75 dikurangkan.
        Assert.Equal(Rothfusz(95, 10) - 0.75, KalkulatorHeatIndex.HitungF(95, 10), 9);
        // 81°F, 5%: (8/4) × √((17−14)/17) = 2 × 0,42008 = 0,84017 dikurangkan.
        Assert.Equal(Rothfusz(81, 5) - 2 * Math.Sqrt(3.0 / 17), KalkulatorHeatIndex.HitungF(81, 5), 9);
    }

    [Fact]
    public void Penyesuaian_KelembapanRendah_DiBatasAtas112F_NolDanTidakNaN()
    {
        // 112 °F, RH 5 %: syarat terpenuhi (80 ≤ T ≤ 112, RH < 13) tetapi √((17−|112−95|)/17) = √0 = 0, jadi pengurangannya 0.
        double hi = KalkulatorHeatIndex.HitungF(112, 5);
        Assert.True(double.IsFinite(hi));
        Assert.Equal(Rothfusz(112, 5), hi, 9);
        // 111 °F: pengurangan ((13−5)/4) × √(1/17) = 2 × 0,24254 = 0,48507 dan benar-benar diterapkan.
        Assert.Equal(Rothfusz(111, 5) - 2 * Math.Sqrt(1.0 / 17), KalkulatorHeatIndex.HitungF(111, 5), 9);
        // 112,5 °F di luar rentang: tanpa penyesuaian (jika diterapkan, akar bilangan negatif = NaN).
        Assert.Equal(Rothfusz(112.5, 5), KalkulatorHeatIndex.HitungF(112.5, 5), 9);
    }

    [Fact]
    public void Penyesuaian_KelembapanTinggi_DiBatasBawah80F_MenambahPointTujuh()
    {
        // 80 °F, RH 90 %: ((90−85)/10) × ((87−80)/5) = 0,5 × 1,4 = 0,7 ditambahkan.
        double hi = KalkulatorHeatIndex.HitungF(80, 90);
        Assert.Equal(Rothfusz(80, 90) + 0.7, hi, 9);
        Assert.InRange(hi - Rothfusz(80, 90), 0.69, 0.71);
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

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void SuhuTidakHingga_Ditolak(double suhu)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => KalkulatorHeatIndex.HitungC(suhu, 70));
        Assert.Throws<ArgumentOutOfRangeException>(() => KalkulatorHeatIndex.HitungF(suhu, 70));
    }

    [Fact]
    public void KelembapanTakHingga_Ditolak() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => KalkulatorHeatIndex.HitungC(30, double.PositiveInfinity));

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

    // 4 contoh BoM (docs/riset/swbgt-bom.md, "Contoh uji"), nilai tak dibulatkan, toleransi ±0,01.
    [Theory]
    [InlineData(30, 70, 32.5832)]
    [InlineData(33, 60, 34.4694)]
    [InlineData(35, 80, 41.3966)]
    [InlineData(28, 90, 33.1424)]
    public void Contoh_BoM(double suhu, double rh, double harapan) =>
        Assert.InRange(KalkulatorWbgt.HitungC(suhu, rh), harapan - 0.01, harapan + 0.01);

    [Fact]
    public void TekananUap_30C_70Persen() => Assert.Equal(29.60, KalkulatorWbgt.TekananUapHpa(30, 70), 2);

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void SuhuTidakHingga_Ditolak(double suhu)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => KalkulatorWbgt.HitungC(suhu, 70));
        Assert.Throws<ArgumentOutOfRangeException>(() => KalkulatorWbgt.TekananUapHpa(suhu, 70));
    }

    [Fact]
    public void KelembapanTakHingga_Ditolak() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => KalkulatorWbgt.HitungC(30, double.PositiveInfinity));

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(double.NaN)]
    public void KelembapanDiLuarRentang_Ditolak(double rh) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => KalkulatorWbgt.HitungC(30, rh));
}
