using Npgsql;

namespace SiagaPanas.Data.Postgres;

/// <summary>
/// Pintu ke database untuk semua repositori: satu <see cref="NpgsqlDataSource"/> per BasisData
/// (dibuat malas agar connection string yang rusak baru terlihat saat dipakai, bukan di konstruktor).
/// </summary>
internal sealed class PemanggilFungsi(Lazy<NpgsqlDataSource> sumber)
{
    public Task<SesiDb> MulaiAsync(bool transaksi = false, CancellationToken ct = default)
    {
        NpgsqlDataSource ds;
        try
        {
            ds = sumber.Value;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            throw new GalatDataException("Connection string PostgreSQL tidak valid: " + e.Message, e);
        }
        return SesiDb.BukaAsync(ds, transaksi, ct);
    }

    public async Task<List<TR>> JalankanFungsiAsync<TR>(string namaFungsi, Action<NpgsqlParameterCollection> isi,
        Func<NpgsqlDataReader, TR> peta, CancellationToken ct = default)
    {
        await using var s = await MulaiAsync(false, ct);
        return await s.JalankanFungsiAsync(namaFungsi, isi, peta, ct);
    }

    public async Task<T> SkalarAsync<T>(string namaFungsi, Action<NpgsqlParameterCollection> isi, CancellationToken ct = default)
    {
        await using var s = await MulaiAsync(false, ct);
        return await s.SkalarAsync<T>(namaFungsi, isi, ct);
    }
}
