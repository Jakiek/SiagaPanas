using SiagaPanas.Core.Model;
using SiagaPanas.Data;

namespace SiagaPanas.Api;

/// <summary>Database tidak dikonfigurasi atau tidak dapat dijangkau; dijawab 503.</summary>
public sealed class ReferensiTidakTersediaException(string pesan, Exception? inner = null) : Exception(pesan, inner);

/// <summary>Sumber data referensi (kota dan ambang WBGT). Dipisah dari BasisData agar test bisa menggantinya.</summary>
public interface ISumberReferensi
{
    /// <summary>true jika ada database yang dikonfigurasi (belum tentu terjangkau).</summary>
    bool Dikonfigurasi { get; }

    Task<bool> TerhubungAsync(CancellationToken ct);

    /// <summary>Daftar kota; melempar <see cref="ReferensiTidakTersediaException"/> jika sumber tidak ada.</summary>
    Task<IReadOnlyList<KotaReferensi>> KotaAsync(CancellationToken ct);

    /// <summary>Ambang WBGT dari database; melempar <see cref="ReferensiTidakTersediaException"/> jika sumber tidak ada.</summary>
    Task<IReadOnlyList<AmbangWbgt>> AmbangWbgtAsync(CancellationToken ct);
}

/// <summary>Implementasi dari PostgreSQL; <paramref name="db"/> null = API berjalan tanpa database.</summary>
public sealed class SumberReferensiDb(BasisData? db) : ISumberReferensi, IAsyncDisposable
{
    private static readonly TimeSpan BatasUji = TimeSpan.FromSeconds(3);

    public bool Dikonfigurasi => db is not null;

    public async Task<bool> TerhubungAsync(CancellationToken ct)
    {
        if (db is null) return false;
        using var batas = CancellationTokenSource.CreateLinkedTokenSource(ct);
        batas.CancelAfter(BatasUji);
        try { return (await db.UjiKoneksiAsync(batas.Token)).Berhasil; }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return false; }
    }

    public async Task<IReadOnlyList<KotaReferensi>> KotaAsync(CancellationToken ct)
    {
        try { return await Wajib().Referensi.KotaReferensiAsync(ct); }
        catch (GalatDataException e) { throw new ReferensiTidakTersediaException(e.Message, e); }
    }

    public async Task<IReadOnlyList<AmbangWbgt>> AmbangWbgtAsync(CancellationToken ct)
    {
        try { return await Wajib().Referensi.AmbangWbgtAsync(ct); }
        catch (GalatDataException e) { throw new ReferensiTidakTersediaException(e.Message, e); }
    }

    private BasisData Wajib() => db ?? throw new ReferensiTidakTersediaException(
        "Database belum dikonfigurasi. Atur env SIAGAPANAS_PG_CONNECTION atau ConnectionStrings:Postgres, lalu jalankan ulang API.");

    public ValueTask DisposeAsync() => db?.DisposeAsync() ?? ValueTask.CompletedTask;
}
