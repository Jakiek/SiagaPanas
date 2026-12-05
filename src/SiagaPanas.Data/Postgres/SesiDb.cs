using System.Text.RegularExpressions;
using Npgsql;

namespace SiagaPanas.Data.Postgres;

/// <summary>
/// Satu koneksi (opsional dengan transaksi) untuk memanggil fungsi SQL. Semua panggilan terparameter;
/// nama fungsi dan parameter diperiksa terhadap daftar putih sebelum dirangkai ke teks SQL.
/// Dibuang tanpa <see cref="KomitAsync"/> = rollback.
/// </summary>
internal sealed partial class SesiDb : IAsyncDisposable
{
    [GeneratedRegex("^[a-z_]+$")] private static partial Regex NamaFungsiAman();
    [GeneratedRegex("^p_[a-z_]+$")] private static partial Regex NamaParameterAman();

    private readonly NpgsqlConnection _koneksi;
    private NpgsqlTransaction? _transaksi;

    private SesiDb(NpgsqlConnection koneksi, NpgsqlTransaction? transaksi)
    {
        _koneksi = koneksi;
        _transaksi = transaksi;
    }

    public static async Task<SesiDb> BukaAsync(NpgsqlDataSource sumber, bool transaksi, CancellationToken ct)
    {
        NpgsqlConnection? k = null;
        try
        {
            k = await sumber.OpenConnectionAsync(ct);
            var tx = transaksi ? await k.BeginTransactionAsync(ct) : null;
            return new SesiDb(k, tx);
        }
        catch (Exception e) when (PenerjemahGalat.Terjemahkan(e) is { } galat)
        {
            if (k is not null) await k.DisposeAsync();
            throw galat;
        }
        catch
        {
            if (k is not null) await k.DisposeAsync();
            throw;
        }
    }

    /// <summary>SELECT * FROM fungsi(p_a => @p_a, ...) dan memetakan tiap baris.</summary>
    public async Task<List<TR>> JalankanFungsiAsync<TR>(string namaFungsi, Action<NpgsqlParameterCollection> isi,
        Func<NpgsqlDataReader, TR> peta, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(peta);
        try
        {
            await using var cmd = BuatPerintah($"SELECT * FROM {{0}}", namaFungsi, isi);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            var hasil = new List<TR>();
            while (await reader.ReadAsync(ct)) hasil.Add(peta(reader));
            return hasil;
        }
        catch (Exception e) when (PenerjemahGalat.Terjemahkan(e) is { } galat)
        {
            throw galat;
        }
    }

    /// <summary>SELECT fungsi(...): fungsi yang mengembalikan satu nilai (id baru atau jumlah baris).</summary>
    public async Task<T> SkalarAsync<T>(string namaFungsi, Action<NpgsqlParameterCollection> isi, CancellationToken ct = default)
    {
        try
        {
            await using var cmd = BuatPerintah("SELECT {0}", namaFungsi, isi);
            object? nilai = await cmd.ExecuteScalarAsync(ct);
            if (nilai is null or DBNull)
                throw new GalatDataException($"Fungsi {namaFungsi} tidak mengembalikan nilai.");
            return (T)nilai;
        }
        catch (Exception e) when (PenerjemahGalat.Terjemahkan(e) is { } galat)
        {
            throw galat;
        }
    }

    public async Task KomitAsync(CancellationToken ct = default)
    {
        if (_transaksi is null) return;
        try
        {
            await _transaksi.CommitAsync(ct);
            _transaksi = null;
        }
        catch (Exception e) when (PenerjemahGalat.Terjemahkan(e) is { } galat)
        {
            throw galat;
        }
    }

    private NpgsqlCommand BuatPerintah(string pola, string namaFungsi, Action<NpgsqlParameterCollection> isi)
    {
        if (!NamaFungsiAman().IsMatch(namaFungsi))
            throw new ArgumentException($"Nama fungsi tidak aman: '{namaFungsi}'.", nameof(namaFungsi));
        ArgumentNullException.ThrowIfNull(isi);

        var cmd = new NpgsqlCommand { Connection = _koneksi, Transaction = _transaksi };
        try
        {
            isi(cmd.Parameters);
            var argumen = new List<string>();
            foreach (NpgsqlParameter p in cmd.Parameters)
            {
                string nama = p.ParameterName.TrimStart('@');
                if (!NamaParameterAman().IsMatch(nama))
                    throw new ArgumentException($"Nama parameter tidak aman: '{nama}'.");
                p.ParameterName = nama;
                argumen.Add($"{nama} => @{nama}");
            }
            cmd.CommandText = string.Format(pola, $"{namaFungsi}({string.Join(", ", argumen)})");
            return cmd;
        }
        catch
        {
            cmd.Dispose();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaksi is not null) await _transaksi.DisposeAsync();
        await _koneksi.DisposeAsync();
    }
}
