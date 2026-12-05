using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Tests;

public class CuacaCacheTests
{
    private static readonly Koordinat K = new(-7.8, 110.4);
    private static readonly DateTime SekarangWib = new(2026, 12, 7, 13, 20, 0);

    [Fact]
    public async Task Sukses_MenyimpanKeCacheDanMengembalikanLangsung()
    {
        var inner = new CuacaPalsu();
        var cache = new CacheMemoriCuaca();
        var d = new CachePenyediaCuaca(inner, cache);

        var hasil = await d.PrakiraanPerJamAsync(K);

        Assert.Equal(SumberData.Langsung, hasil.Sumber);
        Assert.False(hasil.DariCache);
        var tersimpan = await cache.AmbilAsync(K, default);
        Assert.NotNull(tersimpan);
        Assert.Equal(24, tersimpan!.Value.Data.Count);
        Assert.Equal(inner.Diambil, tersimpan.Value.Diambil);
    }

    [Fact]
    public async Task Gagal_MengembalikanCacheDenganSumberCache()
    {
        var inner = new CuacaPalsu();
        var cache = new CacheMemoriCuaca();
        var d = new CachePenyediaCuaca(inner, cache, () => SekarangWib);
        await d.PrakiraanPerJamAsync(K);

        inner.Galat = new HttpRequestException("offline");
        var hasil = await d.PrakiraanPerJamAsync(K);
        Assert.Equal(SumberData.Cache, hasil.Sumber);
        Assert.True(hasil.DariCache);
        Assert.Equal(24, hasil.PerJam.Count);
        Assert.Equal(inner.Diambil, hasil.DiambilPada);

        inner.Galat = new GalatCuacaException("x");
        Assert.Equal(SumberData.Cache, (await d.PrakiraanPerJamAsync(K)).Sumber);
        inner.Galat = new TaskCanceledException("t", new TimeoutException());
        Assert.Equal(SumberData.Cache, (await d.PrakiraanPerJamAsync(K)).Sumber);
    }

    [Fact]
    public async Task KondisiSaatIni_DariCache_JamTerdekatDenganSekarang()
    {
        var inner = new CuacaPalsu(_ => Enumerable.Range(0, 24).Select(j => DataUji.Cuaca(DataUji.Jam(j), suhuC: 20 + j)).ToList());
        var d = new CachePenyediaCuaca(inner, new CacheMemoriCuaca(), () => SekarangWib);
        await d.PrakiraanPerJamAsync(K);

        inner.Galat = new GalatCuacaException("x");
        var k = await d.KondisiSaatIniAsync(K);
        Assert.Equal(SumberData.Cache, k.Sumber);
        Assert.Equal(DataUji.Jam(13), k.Pembacaan.Waktu); // 13.20 → 13.00
    }

    [Fact]
    public async Task GagalTanpaCache_MelemparGalatCuaca()
    {
        var inner = new CuacaPalsu { Galat = new HttpRequestException("offline") };
        var d = new CachePenyediaCuaca(inner, new CacheMemoriCuaca());
        var ex = await Assert.ThrowsAsync<GalatCuacaException>(() => d.PrakiraanPerJamAsync(K));
        Assert.StartsWith("Tidak ada koneksi dan belum ada data tersimpan", ex.Message);
        await Assert.ThrowsAsync<GalatCuacaException>(() => d.KondisiSaatIniAsync(K));
    }

    [Fact]
    public async Task Pembatalan_TidakDiubahMenjadiCache()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var inner = new CuacaPalsu { Galat = new OperationCanceledException(cts.Token) };
        var d = new CachePenyediaCuaca(inner, new CacheMemoriCuaca());
        await Assert.ThrowsAsync<OperationCanceledException>(() => d.PrakiraanPerJamAsync(K, 7, cts.Token));
    }

    [Fact]
    public async Task Banyak_SimpanLaluCadangan()
    {
        var k2 = new Koordinat(-6.2, 106.8);
        var inner = new CuacaPalsu();
        var d = new CachePenyediaCuaca(inner, new CacheMemoriCuaca());
        await d.PrakiraanBanyakAsync([K, k2]);
        inner.Galat = new GalatCuacaException("x");
        var hasil = await d.PrakiraanBanyakAsync([K, k2]);
        Assert.All(hasil, h => Assert.Equal(SumberData.Cache, h.Sumber));
        await Assert.ThrowsAsync<GalatCuacaException>(() => d.PrakiraanBanyakAsync([K, new Koordinat(1, 1)]));
    }

    [Fact]
    public async Task CacheMemori_KunciDibulatkanTigaDesimal()
    {
        var c = new CacheMemoriCuaca();
        await c.SimpanAsync(new Koordinat(-7.80004, 110.40001), DataUji.Rentang(0, 2), DateTimeOffset.UnixEpoch, default);
        Assert.NotNull(await c.AmbilAsync(new Koordinat(-7.8, 110.4), default));
        Assert.Null(await c.AmbilAsync(new Koordinat(-7.81, 110.4), default));
    }

    [Fact]
    public async Task CacheBerkas_BolakBalikDanRusakDianggapKosong()
    {
        string folder = Path.Combine(Path.GetTempPath(), "siagapanas-uji-" + Guid.NewGuid().ToString("N"));
        try
        {
            var c = new CacheBerkasCuaca(folder);
            Assert.Null(await c.AmbilAsync(K, default));
            var data = new List<PembacaanCuaca> { new(DataUji.Jam(5), 27.5, 80, 30.1, 0.2), new(DataUji.Jam(6), 28, 78) };
            var waktu = new DateTimeOffset(2026, 12, 7, 6, 0, 0, TimeSpan.FromHours(7));
            await c.SimpanAsync(K, data, waktu, default);

            var baca = await new CacheBerkasCuaca(folder).AmbilAsync(new Koordinat(-7.8003, 110.4), default); // instance baru
            Assert.NotNull(baca);
            Assert.Equal(data, baca!.Value.Data);
            Assert.Equal(waktu, baca.Value.Diambil);

            string berkas = Directory.GetFiles(Path.Combine(folder, "data", "cache-cuaca"), "*.json").Single();
            File.WriteAllText(berkas, "{rusak");
            Assert.Null(await c.AmbilAsync(K, default));
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }
}
