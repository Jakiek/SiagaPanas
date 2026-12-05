using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Geocoding;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Tests;

/// <summary>Dilewati kecuali env SIAGAPANAS_TES_JARINGAN=1.</summary>
public sealed class FaktaJaringanAttribute : FactAttribute
{
    public FaktaJaringanAttribute()
    {
        if (Environment.GetEnvironmentVariable("SIAGAPANAS_TES_JARINGAN") != "1")
            Skip = "jaringan: set SIAGAPANAS_TES_JARINGAN=1 untuk menjalankan";
    }
}

public class CuacaJaringanTests
{
    [FaktaJaringan]
    public async Task OpenMeteo_Langsung_ParsingBerhasil()
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        var p = new OpenMeteoPenyediaCuaca(http);
        var satu = await p.PrakiraanPerJamAsync(new Koordinat(-7.8, 110.4), 2);
        Assert.Equal(SumberData.Langsung, satu.Sumber);
        Assert.InRange(satu.PerJam.Count, 40, 48);
        Assert.All(satu.PerJam, x => Assert.InRange(x.SuhuC, 10, 50));

        var banyak = await p.PrakiraanBanyakAsync([new Koordinat(-7.8, 110.4), new Koordinat(-6.2, 106.85)], 1);
        Assert.Equal(2, banyak.Count);
        Assert.All(banyak, x => Assert.Equal(24, x.PerJam.Count));

        var kini = await p.KondisiSaatIniAsync(new Koordinat(-7.8, 110.4));
        Assert.InRange(kini.Pembacaan.SuhuC, 10, 50);

        var geo = await new OpenMeteoGeocoder(http).CariAsync("Yogyakarta");
        Assert.NotEmpty(geo);
        Assert.Equal("Indonesia", geo[0].Negara);
    }
}
