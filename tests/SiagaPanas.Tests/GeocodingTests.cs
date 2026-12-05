using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Geocoding;

namespace SiagaPanas.Tests;

public class GeocodingTests
{
    private const string Contoh = """
    {"results":[
      {"id":1,"name":"Sleman","latitude":10.0,"longitude":20.0,"country_code":"US","country":"Amerika","admin1":"Negara Bagian"},
      {"id":2,"name":"Sleman","latitude":-7.7,"longitude":110.33,"country_code":"ID","country":"Indonesia","admin1":"DI Yogyakarta"},
      {"id":3,"name":"","latitude":1,"longitude":1},
      {"id":4,"name":"Rusak","latitude":999,"longitude":1}
    ],"generationtime_ms":0.5}
    """;

    [Fact]
    public void Urai_IndonesiaDuluan_DanBarisTidakValidDibuang()
    {
        var h = PenguraiGeocoding.Urai(Contoh);
        Assert.Equal(2, h.Count);
        Assert.Equal("Indonesia", h[0].Negara);
        Assert.Equal("DI Yogyakarta", h[0].Wilayah);
        Assert.Equal(-7.7, h[0].Koordinat.Lat);
        Assert.Equal("Amerika", h[1].Negara);
    }

    [Fact]
    public void Urai_TanpaResults_ListKosong() => Assert.Empty(PenguraiGeocoding.Urai("""{"generationtime_ms":0.2}"""));

    [Fact]
    public async Task Cari_MembangunUrlDanMenolakNamaTerlaluPendek()
    {
        var h = new HandlerPalsu(_ => new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(Contoh) });
        var g = new OpenMeteoGeocoder(new HttpClient(h));
        var hasil = await g.CariAsync("  Sleman Kota ");
        Assert.Equal(2, hasil.Count);
        string url = h.Permintaan.Single().AbsoluteUri;
        Assert.Contains("name=Sleman%20Kota", url);
        Assert.Contains("count=8", url);
        Assert.Contains("language=id", url);
        await Assert.ThrowsAsync<ArgumentException>(() => g.CariAsync("a"));
        await Assert.ThrowsAsync<ArgumentException>(() => g.CariAsync(new string('x', 101)));
    }

    [Fact]
    public async Task Cari_GalatHttp_GalatCuaca()
    {
        var h = new HandlerPalsu(_ => new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable));
        await Assert.ThrowsAsync<GalatCuacaException>(() => new OpenMeteoGeocoder(new HttpClient(h)).CariAsync("Sleman"));
    }
}
