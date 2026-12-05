using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Tests;

public class CuacaPenguraiTests
{
    private const string Satu = """
    {"latitude":-7.8,"longitude":110.4,
     "current":{"time":"2026-12-07T10:15","interval":900,"temperature_2m":31.2,"relative_humidity_2m":66,"apparent_temperature":37.1,"uv_index":6.5},
     "hourly":{"time":["2026-12-07T00:00","2026-12-07T01:00","2026-12-07T02:00"],
               "temperature_2m":[26.1,25.9,null],
               "relative_humidity_2m":[88,90,92],
               "apparent_temperature":[29.0,null,28.0],
               "uv_index":[0,0,0.3]}}
    """;

    [Fact]
    public void ObjekTunggal_ParsingJamDanSaatIni_JamDenganSuhuNullDilewati()
    {
        var hasil = PenguraiOpenMeteo.Urai(Satu);
        var l = Assert.Single(hasil);
        Assert.Equal(2, l.PerJam.Count); // jam ke-3 suhu null dilewati
        Assert.Equal(new DateTime(2026, 12, 7, 0, 0, 0), l.PerJam[0].Waktu);
        Assert.Equal(DateTimeKind.Unspecified, l.PerJam[0].Waktu.Kind);
        Assert.Equal(26.1, l.PerJam[0].SuhuC);
        Assert.Equal(88, l.PerJam[0].Kelembapan);
        Assert.Equal(29.0, l.PerJam[0].SuhuSemuC);
        Assert.Null(l.PerJam[1].SuhuSemuC);
        Assert.Equal(0, l.PerJam[0].IndeksUv);
        Assert.NotNull(l.SaatIni);
        Assert.Equal(new DateTime(2026, 12, 7, 10, 15, 0), l.SaatIni!.Waktu);
        Assert.Equal(31.2, l.SaatIni.SuhuC);
        Assert.Equal(6.5, l.SaatIni.IndeksUv);
    }

    [Fact]
    public void NilaiDiLuarRentangValid_JamDilewati_TidakMelempar()
    {
        // RH 150 (jam 1), suhu 999 (jam 2), RH -5 (jam 3) dilewati; jam 4 valid. Current dengan RH 130 → SaatIni null.
        const string json = """
        {"current":{"time":"2026-12-07T10:15","temperature_2m":31.2,"relative_humidity_2m":130},
         "hourly":{"time":["2026-12-07T00:00","2026-12-07T01:00","2026-12-07T02:00","2026-12-07T03:00"],
                   "temperature_2m":[26,27,999,28],"relative_humidity_2m":[150,-5,80,81]}}
        """;
        var l = Assert.Single(PenguraiOpenMeteo.Urai(json));
        var p = Assert.Single(l.PerJam);
        Assert.Equal(28, p.SuhuC);
        Assert.Equal(81, p.Kelembapan);
        Assert.Null(l.SaatIni);
    }

    [Fact]
    public void KelembapanNull_JamDilewati()
    {
        const string json = """{"hourly":{"time":["2026-12-07T00:00","2026-12-07T01:00"],"temperature_2m":[26,27],"relative_humidity_2m":[null,80]}}""";
        var l = Assert.Single(PenguraiOpenMeteo.Urai(json));
        var p = Assert.Single(l.PerJam);
        Assert.Equal(27, p.SuhuC);
        Assert.Null(p.SuhuSemuC); // properti apparent_temperature tidak ada
        Assert.Null(l.SaatIni);
    }

    [Fact]
    public void ArrayLokasi_UrutanSamaDenganPermintaan()
    {
        const string json = """
        [{"hourly":{"time":["2026-12-07T00:00"],"temperature_2m":[20],"relative_humidity_2m":[50]}},
         {"hourly":{"time":["2026-12-07T00:00"],"temperature_2m":[30],"relative_humidity_2m":[60]}}]
        """;
        var hasil = PenguraiOpenMeteo.Urai(json);
        Assert.Equal(2, hasil.Count);
        Assert.Equal(20, hasil[0].PerJam[0].SuhuC);
        Assert.Equal(30, hasil[1].PerJam[0].SuhuC);
    }

    [Fact]
    public void JsonGalat_MelemparGalatCuaca()
    {
        const string json = """{"error":true,"reason":"Latitude must be in range of -90 to 90°."}""";
        var ex = Assert.Throws<GalatCuacaException>(() => PenguraiOpenMeteo.Urai(json));
        Assert.Contains("Latitude must be", ex.Message);
        Assert.Equal("Latitude must be in range of -90 to 90°.", PenguraiOpenMeteo.AlasanGalat(json));
        Assert.Null(PenguraiOpenMeteo.AlasanGalat(Satu));
    }

    [Fact]
    public void JsonRusakAtauTanpaProperti_MelemparGalatCuaca()
    {
        Assert.Throws<GalatCuacaException>(() => PenguraiOpenMeteo.Urai("<html>bukan json"));
        Assert.Throws<GalatCuacaException>(() => PenguraiOpenMeteo.Urai("""{"hourly":{"time":["2026-12-07T00:00"]}}"""));
    }

    [Fact]
    public void BuatUrl_MultiKoordinatDipisahKoma_InvariantCulture()
    {
        string url = OpenMeteoPenyediaCuaca.BuatUrl([new Koordinat(-7.8, 110.4), new Koordinat(-6.2, 106.85)], 30);
        Assert.Contains("latitude=-7.8,-6.2", url);
        Assert.Contains("longitude=110.4,106.85", url);
        Assert.Contains("forecast_days=16", url); // dibatasi 16
        Assert.Contains("hourly=temperature_2m,relative_humidity_2m,apparent_temperature,uv_index", url);
        Assert.Contains("current=temperature_2m,relative_humidity_2m,apparent_temperature,uv_index", url);
        Assert.Contains("timezone=Asia%2FJakarta", url);
    }

    private static OpenMeteoPenyediaCuaca Klien(HandlerPalsu h) => new(new HttpClient(h));

    [Fact]
    public async Task Klien_Sukses_SumberLangsung()
    {
        var h = new HandlerPalsu(_ => new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(Satu) });
        var hasil = await Klien(h).PrakiraanPerJamAsync(DataUji.Yogyakarta, 1);
        Assert.Equal(SumberData.Langsung, hasil.Sumber);
        Assert.Equal(2, hasil.PerJam.Count);
        var saatIni = await Klien(h).KondisiSaatIniAsync(DataUji.Yogyakarta);
        Assert.Equal(31.2, saatIni.Pembacaan.SuhuC);
    }

    [Fact]
    public async Task Klien_Status400DenganAlasan_GalatCuaca()
    {
        var h = new HandlerPalsu(_ => new HttpResponseMessage(System.Net.HttpStatusCode.BadRequest)
            { Content = new StringContent("""{"error":true,"reason":"Parameter salah"}""") });
        var ex = await Assert.ThrowsAsync<GalatCuacaException>(() => Klien(h).PrakiraanPerJamAsync(DataUji.Yogyakarta));
        Assert.Contains("Parameter salah", ex.Message);
    }

    [Fact]
    public async Task Klien_Status500_GalatCuaca()
    {
        var h = new HandlerPalsu(_ => new HttpResponseMessage(System.Net.HttpStatusCode.InternalServerError) { Content = new StringContent("") });
        await Assert.ThrowsAsync<GalatCuacaException>(() => Klien(h).PrakiraanPerJamAsync(DataUji.Yogyakarta));
    }

    [Fact]
    public async Task Klien_Timeout_GalatCuaca()
    {
        var h = new HandlerPalsu(_ => throw new TaskCanceledException("timeout", new TimeoutException()));
        var ex = await Assert.ThrowsAsync<GalatCuacaException>(() => Klien(h).PrakiraanPerJamAsync(DataUji.Yogyakarta));
        Assert.Contains("tepat waktu", ex.Message);
    }

    [Fact]
    public async Task Klien_BanyakKoordinat_JumlahTidakCocok_Galat()
    {
        var h = new HandlerPalsu(_ => new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(Satu) });
        await Assert.ThrowsAsync<GalatCuacaException>(() =>
            Klien(h).PrakiraanBanyakAsync([DataUji.Yogyakarta, new Koordinat(-6.2, 106.8)]));
    }
}
