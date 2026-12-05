using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Cuaca;

/// <summary>Penyimpanan prakiraan terakhir per titik, dipakai saat offline.</summary>
public interface ICacheCuaca
{
    Task SimpanAsync(Koordinat k, IReadOnlyList<PembacaanCuaca> data, DateTimeOffset diambil, CancellationToken ct);
    Task<(IReadOnlyList<PembacaanCuaca> Data, DateTimeOffset Diambil)?> AmbilAsync(Koordinat k, CancellationToken ct);
}

internal static class KunciCache
{
    /// <summary>Koordinat dibulatkan 3 desimal (≈110 m); mis. "-7.800_110.400". Nol negatif dinormalkan.</summary>
    public static string Dari(Koordinat k)
    {
        var inv = CultureInfo.InvariantCulture;
        return $"{(Math.Round(k.Lat, 3) + 0.0).ToString("F3", inv)}_{(Math.Round(k.Lon, 3) + 0.0).ToString("F3", inv)}";
    }
}

/// <summary>Cache dalam memori (hilang saat aplikasi ditutup).</summary>
public sealed class CacheMemoriCuaca : ICacheCuaca
{
    private readonly ConcurrentDictionary<string, (IReadOnlyList<PembacaanCuaca> Data, DateTimeOffset Diambil)> _isi = new();

    public Task SimpanAsync(Koordinat k, IReadOnlyList<PembacaanCuaca> data, DateTimeOffset diambil, CancellationToken ct)
    {
        _isi[KunciCache.Dari(k)] = (data.ToList(), diambil);
        return Task.CompletedTask;
    }

    public Task<(IReadOnlyList<PembacaanCuaca> Data, DateTimeOffset Diambil)?> AmbilAsync(Koordinat k, CancellationToken ct) =>
        Task.FromResult<(IReadOnlyList<PembacaanCuaca>, DateTimeOffset)?>(
            _isi.TryGetValue(KunciCache.Dari(k), out var v) ? v : null);
}

/// <summary>
/// Cache berkas JSON di <c>&lt;folder&gt;/data/cache-cuaca/&lt;lat&gt;_&lt;lon&gt;.json</c>. Satu berkas per titik (kunci dibulatkan).
/// Berkas rusak dianggap tidak ada. Penulisan atomik (berkas sementara lalu pindah).
/// </summary>
public sealed class CacheBerkasCuaca : ICacheCuaca
{
    private sealed record Isi(DateTimeOffset Diambil, List<PembacaanCuaca> Data);

    private readonly string _folder;
    private readonly SemaphoreSlim _kunci = new(1, 1);

    public CacheBerkasCuaca(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        _folder = Path.Combine(folder, "data", "cache-cuaca");
    }

    private string Jalur(Koordinat k) => Path.Combine(_folder, KunciCache.Dari(k) + ".json");

    public async Task SimpanAsync(Koordinat k, IReadOnlyList<PembacaanCuaca> data, DateTimeOffset diambil, CancellationToken ct)
    {
        await _kunci.WaitAsync(ct);
        try
        {
            Directory.CreateDirectory(_folder);
            string jalur = Jalur(k), sementara = jalur + ".tmp";
            await File.WriteAllTextAsync(sementara, JsonSerializer.Serialize(new Isi(diambil, data.ToList())), ct);
            File.Move(sementara, jalur, overwrite: true);
        }
        finally { _kunci.Release(); }
    }

    public async Task<(IReadOnlyList<PembacaanCuaca> Data, DateTimeOffset Diambil)?> AmbilAsync(Koordinat k, CancellationToken ct)
    {
        await _kunci.WaitAsync(ct);
        try
        {
            string jalur = Jalur(k);
            if (!File.Exists(jalur)) return null;
            var isi = JsonSerializer.Deserialize<Isi>(await File.ReadAllTextAsync(jalur, ct));
            return isi is null ? null : (isi.Data, isi.Diambil);
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            return null;
        }
        finally { _kunci.Release(); }
    }
}
