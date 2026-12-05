using Npgsql;
using SiagaPanas.Core.Kontrak;

namespace SiagaPanas.Data.Postgres;

/// <summary>
/// Dasar repositori entitas ber-Id. <see cref="SimpanAsync"/> adalah template method:
/// Validasi → (Id == 0 ? InsertInternalAsync : UpdateInternalAsync). Turunan hanya mengisi langkah-langkahnya.
/// </summary>
internal abstract class RepositoriBasis<T>(PemanggilFungsi db) : IRepositori<T> where T : class
{
    private readonly PemanggilFungsi _db = db ?? throw new ArgumentNullException(nameof(db));

    /// <summary>Nama entitas untuk pesan galat, mis. "Lokasi".</summary>
    protected abstract string NamaEntitas { get; }

    /// <summary>Nama fungsi SQL penghapus (menerima p_id dan mengembalikan jumlah baris).</summary>
    protected abstract string FungsiHapus { get; }

    protected abstract int AmbilId(T entitas);
    protected abstract void TetapkanId(T entitas, int id);

    /// <summary>Pemeriksaan tambahan sebelum menyentuh database. Melempar jika entitas tidak boleh disimpan.</summary>
    protected virtual void Validasi(T entitas) => ArgumentNullException.ThrowIfNull(entitas);

    /// <summary>Menyisipkan dan mengembalikan Id baru.</summary>
    protected abstract Task<int> InsertInternalAsync(T entitas, CancellationToken ct);

    /// <summary>Memperbarui dan mengembalikan jumlah baris terdampak (0 = Id tidak ada).</summary>
    protected abstract Task<int> UpdateInternalAsync(T entitas, CancellationToken ct);

    public abstract Task<IReadOnlyList<T>> SemuaAsync(CancellationToken ct = default);
    public abstract Task<T?> AmbilAsync(int id, CancellationToken ct = default);

    public async Task<int> SimpanAsync(T entitas, CancellationToken ct = default)
    {
        Validasi(entitas);
        int id = AmbilId(entitas);
        if (id == 0)
        {
            int baru = await InsertInternalAsync(entitas, ct);
            TetapkanId(entitas, baru);
            return baru;
        }
        if (await UpdateInternalAsync(entitas, ct) == 0) throw TidakDitemukan(id);
        return id;
    }

    public async Task HapusAsync(int id, CancellationToken ct = default)
    {
        int n = await SkalarAsync<int>(FungsiHapus, p => p.Int("p_id", id), ct);
        if (n == 0) throw TidakDitemukan(id);
    }

    protected DataTidakDitemukanException TidakDitemukan(int id) =>
        new($"{NamaEntitas} dengan id {id} tidak ditemukan (mungkin sudah dihapus).");

    // ---- pembantu untuk turunan ----
    protected Task<SesiDb> BukaKoneksiAsync(bool transaksi = false, CancellationToken ct = default) =>
        _db.MulaiAsync(transaksi, ct);

    protected Task<List<TR>> JalankanFungsiAsync<TR>(string namaFungsi, Action<NpgsqlParameterCollection> isi,
        Func<NpgsqlDataReader, TR> peta, CancellationToken ct = default) =>
        _db.JalankanFungsiAsync(namaFungsi, isi, peta, ct, NamaEntitas);

    protected Task<TR> SkalarAsync<TR>(string namaFungsi, Action<NpgsqlParameterCollection> isi, CancellationToken ct = default) =>
        _db.SkalarAsync<TR>(namaFungsi, isi, ct);
}
