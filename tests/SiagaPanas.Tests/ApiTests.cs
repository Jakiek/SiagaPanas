using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SiagaPanas.Api;
using SiagaPanas.Core;
using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Tests;

internal sealed class SumberReferensiPalsu(bool ada) : ISumberReferensi
{
    public bool Dikonfigurasi => ada;
    public Task<bool> TerhubungAsync(CancellationToken ct) => Task.FromResult(ada);

    public Task<IReadOnlyList<KotaReferensi>> KotaAsync(CancellationToken ct) =>
        ada ? Task.FromResult<IReadOnlyList<KotaReferensi>>(
                Enumerable.Range(1, 12).Select(i => new KotaReferensi(i, $"Kota {i:00}", "Provinsi", new Koordinat(-6 - i * 0.3, 106 + i * 0.5))).ToList())
            : throw new ReferensiTidakTersediaException("Database belum dikonfigurasi.");

    public Task<IReadOnlyList<AmbangWbgt>> AmbangWbgtAsync(CancellationToken ct) =>
        throw new ReferensiTidakTersediaException("Database belum dikonfigurasi.");
}

public class ApiFactory(IPenyediaCuaca? cuaca = null, ISumberReferensi? sumber = null) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("SIAGAPANAS_PG_CONNECTION", "");
        builder.UseSetting("ConnectionStrings:Postgres", "");
        builder.ConfigureServices(s =>
        {
            s.RemoveAll<IPenyediaCuaca>();
            s.AddSingleton<IPenyediaCuaca>(cuaca ?? new DataContohCuaca());
            if (sumber is not null) { s.RemoveAll<ISumberReferensi>(); s.AddSingleton(sumber); }
        });
    }
}

public class ApiTests
{
    private static ApiFactory Pabrik(ISumberReferensi? sumber = null) => new(sumber: sumber ?? new SumberReferensiPalsu(true));
    private const string Yogya = "lat=-7.7956&lon=110.3695";

    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    private static string Besok() => WaktuWib.Sekarang().Date.AddDays(1).ToString("yyyy-MM-dd'T'HH:mm", System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public async Task Kesehatan_ok_dengan_db_terhubung()
    {
        using var f = Pabrik(); using var c = f.CreateClient();
        var r = await c.GetAsync("/api/kesehatan");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.Equal("ok", j.GetProperty("status").GetString());
        Assert.Equal("terhubung", j.GetProperty("db").GetString());
        Assert.True(j.TryGetProperty("waktuWib", out _));
        Assert.True(j.TryGetProperty("versi", out _));
    }

    [Fact]
    public async Task Tanpa_database_kesehatan_200_dan_kota_503()
    {
        using var f = new ApiFactory(); // sumber asli, tanpa connection string
        using var c = f.CreateClient();
        var k = await c.GetAsync("/api/kesehatan");
        Assert.Equal(HttpStatusCode.OK, k.StatusCode);
        Assert.Equal("tidak tersedia", (await Json(k)).GetProperty("db").GetString());

        var kota = await c.GetAsync("/api/kota");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, kota.StatusCode);
        Assert.Contains("Database", (await Json(kota)).GetProperty("galat").GetString());

        // risiko tetap jalan dengan ambang bawaan
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync($"/api/wbgt?{Yogya}")).StatusCode);
    }

    [Fact]
    public async Task Kota_mengembalikan_12()
    {
        using var f = Pabrik(); using var c = f.CreateClient();
        var j = await Json(await c.GetAsync("/api/kota"));
        Assert.Equal(12, j.GetArrayLength());
        Assert.True(j[0].TryGetProperty("nama", out _));
    }

    [Fact]
    public async Task Risiko_168_jam_dengan_level_valid()
    {
        using var f = Pabrik(); using var c = f.CreateClient();
        var j = await Json(await c.GetAsync($"/api/risiko?{Yogya}"));
        var jam = j.GetProperty("jam");
        Assert.Equal(168, jam.GetArrayLength());
        Assert.Equal("data_contoh", j.GetProperty("sumberData").GetString());
        Assert.True(j.TryGetProperty("diambilPada", out _));
        foreach (var h in jam.EnumerateArray())
        {
            Assert.InRange(h.GetProperty("levelDasar").GetInt32(), 0, 4);
            Assert.InRange(h.GetProperty("levelEfektif").GetInt32(), 0, 4);
            Assert.False(string.IsNullOrEmpty(h.GetProperty("namaLevel").GetString()));
            Assert.True(h.TryGetProperty("heatIndexC", out _));
            Assert.True(h.TryGetProperty("suhuC", out _));
            Assert.True(h.TryGetProperty("kelembapan", out _));
        }
    }

    [Fact]
    public async Task Rentan_tidak_menurunkan_level_dan_menaikkan_minimal_satu_jam()
    {
        using var f = Pabrik(); using var c = f.CreateClient();
        var a = (await Json(await c.GetAsync($"/api/risiko?{Yogya}&hari=1"))).GetProperty("jam").EnumerateArray().ToList();
        var b = (await Json(await c.GetAsync($"/api/risiko?{Yogya}&hari=1&rentan=true"))).GetProperty("jam").EnumerateArray().ToList();
        Assert.Equal(24, a.Count);
        for (int i = 0; i < 24; i++)
            Assert.True(b[i].GetProperty("levelEfektif").GetInt32() >= a[i].GetProperty("levelEfektif").GetInt32());
        Assert.Contains(Enumerable.Range(0, 24), i => b[i].GetProperty("levelEfektif").GetInt32() > a[i].GetProperty("levelEfektif").GetInt32());
    }

    [Theory]
    [InlineData("terlatih")]
    [InlineData("belum_terlatih")]
    public async Task Wbgt_168_jam_dengan_aksi(string profil)
    {
        using var f = Pabrik(); using var c = f.CreateClient();
        var j = await Json(await c.GetAsync($"/api/wbgt?{Yogya}&profil={profil}"));
        Assert.Equal(profil, j.GetProperty("profil").GetString());
        var jam = j.GetProperty("jam");
        Assert.Equal(168, jam.GetArrayLength());
        foreach (var h in jam.EnumerateArray())
        {
            Assert.InRange(h.GetProperty("levelEfektif").GetInt32(), 0, 4);
            Assert.False(string.IsNullOrEmpty(h.GetProperty("aksiSingkat").GetString()));
            Assert.True(h.TryGetProperty("wbgtC", out _));
        }
    }

    [Fact]
    public async Task JamAman_pagi_untuk_data_contoh()
    {
        // Data contoh: heat index level 1 hanya pukul 05.00 dalam jam operasional, jadi 1 jam = 05.00 esok hari.
        using var f = Pabrik(); using var c = f.CreateClient();
        var j = await Json(await c.GetAsync($"/api/jam-aman?{Yogya}&mulai={Besok()}&durasi_jam=1"));
        string aman = j.GetProperty("jamAman").GetString()!;
        Assert.NotNull(aman);
        var t = DateTime.ParseExact(aman, "yyyy-MM-dd'T'HH:mm", null);
        Assert.Equal(5, t.Hour);
        Assert.Contains("05.00", j.GetProperty("pesan").GetString());
    }

    [Fact]
    public async Task JamAman_data_contoh_heat_index_2_jam_tidak_ada_tetapi_olahraga_dapat_jam_tanpa_matahari()
    {
        using var f = Pabrik(); using var c = f.CreateClient();

        // Kegiatan umum 2 jam: data contoh terlalu panas sepanjang jam operasional.
        var umum = await Json(await c.GetAsync($"/api/jam-aman?{Yogya}&mulai={Besok()}&durasi_jam=2"));
        Assert.Equal(JsonValueKind.Null, umum.GetProperty("jamAman").ValueKind);

        // Olahraga peserta terlatih 1 jam: jam tanpa sinar matahari langsung memakai WBGT teduh (docs/riset/wbgt-teduh.md),
        // sehingga ada jam aman di pagi buta/malam, bukan saat matahari bersinar (07.00-17.00 pada data contoh).
        var olahraga = await Json(await c.GetAsync($"/api/jam-aman?{Yogya}&mulai={Besok()}&durasi_jam=1&profil=terlatih"));
        Assert.Equal(JsonValueKind.String, olahraga.GetProperty("jamAman").ValueKind);
        var jam = DateTime.Parse(olahraga.GetProperty("jamAman").GetString()!, System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(jam.Hour is < 7 or >= 18, $"jam aman {jam:HH:mm} seharusnya di luar jam bermatahari");
    }

    [Fact]
    public async Task JamAman_null_jika_semua_jam_berbahaya()
    {
        var panas = new CuacaPalsu(_ => Enumerable.Range(0, 24 * 8)
            .Select(i => new PembacaanCuaca(WaktuWib.Sekarang().Date.AddHours(i), 38, 80)).ToList());
        using var f = new ApiFactory(panas);
        using var c = f.CreateClient();
        var j = await Json(await c.GetAsync($"/api/jam-aman?{Yogya}&mulai={Besok()}"));
        Assert.Equal(JsonValueKind.Null, j.GetProperty("jamAman").ValueKind);
        Assert.Contains("Tidak ada jam aman dalam 7 hari", j.GetProperty("pesan").GetString());
    }

    [Fact]
    public async Task Jelajah_peringkat_12_kota_menurun()
    {
        using var f = Pabrik(); using var c = f.CreateClient();
        var j = await Json(await c.GetAsync("/api/jelajah"));
        var p = j.GetProperty("peringkat");
        Assert.Equal(12, p.GetArrayLength());
        var hi = p.EnumerateArray().Select(x => x.GetProperty("heatIndexMaksC").GetDouble()).ToList();
        Assert.Equal(hi.OrderByDescending(x => x), hi);
        Assert.Equal(1, p[0].GetProperty("peringkat").GetInt32());
    }

    [Theory]
    [InlineData("/api/risiko?lat=91&lon=110")]
    [InlineData("/api/risiko?lat=-91&lon=110")]
    [InlineData("/api/risiko?lat=-7&lon=181")]
    [InlineData("/api/risiko?lat=abc&lon=110")]
    [InlineData("/api/risiko?lon=110")]
    [InlineData("/api/risiko?lat=-7&lon=110&hari=0")]
    [InlineData("/api/risiko?lat=-7&lon=110&hari=17")]
    [InlineData("/api/risiko?lat=-7&lon=110&rentan=mungkin")]
    [InlineData("/api/wbgt?lat=-7&lon=110&profil=pemula")]
    [InlineData("/api/wbgt?lat=-7&lon=110&profil=Terlatih")]
    [InlineData("/api/jam-aman?lat=-7&lon=110&durasi_jam=0")]
    [InlineData("/api/jam-aman?lat=-7&lon=110&durasi_jam=13")]
    [InlineData("/api/jam-aman?lat=-7&lon=110&profil=x")]
    [InlineData("/api/jam-aman?lat=-7&lon=110&mulai=kemarin")]
    [InlineData("/api/jam-aman?lat=-7&lon=110&mulai=2020-01-01T06:00")]
    public async Task Masukan_salah_dijawab_400_berbahasa_Indonesia(string url)
    {
        using var f = Pabrik(); using var c = f.CreateClient();
        var r = await c.GetAsync(url);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        string galat = (await Json(r)).GetProperty("galat").GetString()!;
        Assert.Contains("Parameter", galat);
    }

    [Fact]
    public async Task Galat_cuaca_dijawab_503()
    {
        var palsu = new CuacaPalsu { Galat = new GalatCuacaException("Layanan cuaca sedang gangguan.") };
        using var f = new ApiFactory(palsu, new SumberReferensiPalsu(true));
        using var c = f.CreateClient();
        foreach (var url in new[] { $"/api/risiko?{Yogya}", $"/api/wbgt?{Yogya}", "/api/jelajah", $"/api/jam-aman?{Yogya}&mulai={Besok()}" })
        {
            var r = await c.GetAsync(url);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, r.StatusCode);
            Assert.Equal("Layanan cuaca sedang gangguan.", (await Json(r)).GetProperty("galat").GetString());
        }
    }

    [Fact]
    public async Task Galat_tak_terduga_dijawab_500_generik()
    {
        var palsu = new CuacaPalsu { Galat = new InvalidOperationException("rahasia internal") };
        using var f = new ApiFactory(palsu);
        using var c = f.CreateClient();
        var r = await c.GetAsync($"/api/risiko?{Yogya}");
        Assert.Equal(HttpStatusCode.InternalServerError, r.StatusCode);
        string galat = (await Json(r)).GetProperty("galat").GetString()!;
        Assert.DoesNotContain("rahasia", galat);
    }

    [Fact]
    public async Task Read_only_dan_CORS()
    {
        using var f = Pabrik(); using var c = f.CreateClient();
        foreach (var m in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete })
            Assert.Equal(HttpStatusCode.MethodNotAllowed, (await c.SendAsync(new HttpRequestMessage(m, "/api/kota"))).StatusCode);

        var req = new HttpRequestMessage(HttpMethod.Get, "/api/kesehatan");
        req.Headers.Add("Origin", "https://sekolah.example");
        var r = await c.SendAsync(req);
        Assert.Equal("*", r.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task OpenApi_tersedia()
    {
        using var f = Pabrik(); using var c = f.CreateClient();
        var r = await c.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Contains("/api/jam-aman", await r.Content.ReadAsStringAsync());
    }

    [FaktaDb]
    public async Task Kota_dari_database_asli_12()
    {
        using var f = new ApiFactory();
        using var c = f.WithWebHostBuilder(b => b.UseSetting("SIAGAPANAS_PG_CONNECTION", DataDb.ConnectionString!)).CreateClient();
        var j = await Json(await c.GetAsync("/api/kota"));
        Assert.Equal(12, j.GetArrayLength());
        Assert.Equal("terhubung", (await Json(await c.GetAsync("/api/kesehatan"))).GetProperty("db").GetString());
    }
}
