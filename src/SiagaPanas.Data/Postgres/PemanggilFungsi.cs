using Npgsql;

namespace SiagaPanas.Data.Postgres;

/// <summary>
/// Pintu ke database untuk semua repositori: satu <see cref="NpgsqlDataSource"/> per BasisData
/// (dibuat malas agar connection string yang rusak baru terlihat saat dipakai, bukan di konstruktor).
/// </summary>
internal sealed class PemanggilFungsi(Lazy<NpgsqlDataSource> sumber)
{
    private static readonly TimeSpan JedaUlang = TimeSpan.FromMilliseconds(150);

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

    /// <summary>
    /// Fungsi baca (SELECT): bila gagal karena galat sementara (<see cref="NpgsqlException.IsTransient"/>, bukan waktu tunggu
    /// habis) dicoba satu kali lagi. Fungsi tulis memakai <see cref="SkalarAsync{T}"/> dan tidak pernah diulang otomatis.
    /// </summary>
    public async Task<List<TR>> JalankanFungsiAsync<TR>(string namaFungsi, Action<NpgsqlParameterCollection> isi,
        Func<NpgsqlDataReader, TR> peta, CancellationToken ct = default, string? entitas = null)
    {
        SesiDb.PastikanFungsiAman(namaFungsi); // gagal cepat, sebelum koneksi dibuka
        try
        {
            return await CobaAsync();
        }
        catch (GalatDataException g) when (BolehDiulang(g) && !ct.IsCancellationRequested)
        {
            await Task.Delay(JedaUlang, ct);
            return await CobaAsync();
        }

        async Task<List<TR>> CobaAsync()
        {
            await using var s = await MulaiAsync(false, ct);
            return await s.JalankanFungsiAsync(namaFungsi, isi, peta, ct, entitas);
        }
    }

    public async Task<T> SkalarAsync<T>(string namaFungsi, Action<NpgsqlParameterCollection> isi, CancellationToken ct = default)
    {
        SesiDb.PastikanFungsiAman(namaFungsi);
        await using var s = await MulaiAsync(false, ct);
        return await s.SkalarAsync<T>(namaFungsi, isi, ct);
    }

    private static bool BolehDiulang(GalatDataException g) =>
        g.InnerException is NpgsqlException { IsTransient: true } n && n.InnerException is not TimeoutException;
}
