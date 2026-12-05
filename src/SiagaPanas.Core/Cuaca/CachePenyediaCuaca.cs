using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Cuaca;

/// <summary>
/// Dekorator: meneruskan ke penyedia asli dan menyimpan hasil ke cache. Jika penyedia gagal
/// (galat cuaca, jaringan, timeout), mengembalikan data cache dengan Sumber=Cache.
/// </summary>
public sealed class CachePenyediaCuaca(IPenyediaCuaca inner, ICacheCuaca cache, Func<DateTime>? sekarangWib = null) : IPenyediaCuaca
{
    private readonly IPenyediaCuaca _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    private readonly ICacheCuaca _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    private readonly Func<DateTime> _sekarang = sekarangWib ?? WaktuWib.Sekarang;

    public async Task<HasilPrakiraan> PrakiraanPerJamAsync(Koordinat k, int hari = 7, CancellationToken ct = default)
    {
        try
        {
            var hasil = await _inner.PrakiraanPerJamAsync(k, hari, ct);
            await SimpanAman(k, hasil, ct);
            return hasil;
        }
        catch (Exception ex) when (BolehCadangan(ex, ct))
        {
            return await DariCache(k, ex, ct);
        }
    }

    public async Task<IReadOnlyList<HasilPrakiraan>> PrakiraanBanyakAsync(IReadOnlyList<Koordinat> daftar, int hari = 7, CancellationToken ct = default)
    {
        try
        {
            var hasil = await _inner.PrakiraanBanyakAsync(daftar, hari, ct);
            for (int i = 0; i < daftar.Count && i < hasil.Count; i++) await SimpanAman(daftar[i], hasil[i], ct);
            return hasil;
        }
        catch (Exception ex) when (BolehCadangan(ex, ct))
        {
            var semua = new List<HasilPrakiraan>();
            foreach (var k in daftar) semua.Add(await DariCache(k, ex, ct));
            return semua;
        }
    }

    public async Task<KondisiSaatIni> KondisiSaatIniAsync(Koordinat k, CancellationToken ct = default)
    {
        try
        {
            return await _inner.KondisiSaatIniAsync(k, ct);
        }
        catch (Exception ex) when (BolehCadangan(ex, ct))
        {
            var cadangan = await DariCache(k, ex, ct);
            var sekarang = _sekarang();
            var terdekat = cadangan.PerJam.OrderBy(p => Math.Abs((p.Waktu - sekarang).Ticks)).First();
            return new KondisiSaatIni(terdekat, cadangan.DiambilPada, SumberData.Cache);
        }
    }

    private static bool BolehCadangan(Exception ex, CancellationToken ct) =>
        ex is GalatCuacaException or HttpRequestException or TimeoutException
        || (ex is OperationCanceledException && !ct.IsCancellationRequested);

    private async Task SimpanAman(Koordinat k, HasilPrakiraan hasil, CancellationToken ct)
    {
        if (hasil.Sumber != SumberData.Langsung || hasil.PerJam.Count == 0) return;
        try { await _cache.SimpanAsync(k, hasil.PerJam, hasil.DiambilPada, ct); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* gagal menyimpan cache tidak boleh menggagalkan data segar */ }
    }

    private async Task<HasilPrakiraan> DariCache(Koordinat k, Exception asal, CancellationToken ct)
    {
        var tersimpan = await _cache.AmbilAsync(k, ct);
        if (tersimpan is not { Data.Count: > 0 } t)
            throw new GalatCuacaException("Tidak ada koneksi dan belum ada data tersimpan. Sambungkan internet lalu coba lagi.", asal);
        return new HasilPrakiraan(t.Data, t.Diambil, SumberData.Cache);
    }
}
