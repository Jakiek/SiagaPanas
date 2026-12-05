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
    // \z (bukan $): '$' juga cocok sebelum baris baru di akhir, sehingga "st_x\n" lolos.
    [GeneratedRegex(@"^[a-z_]+\z")] private static partial Regex NamaFungsiAman();
    [GeneratedRegex(@"^p_[a-z_]+\z")] private static partial Regex NamaParameterAman();

    /// <summary>Daftar putih nama persis fungsi SQL yang dipanggil lapisan Data. Tambahkan di sini bila repositori memakai fungsi baru.</summary>
    private static readonly HashSet<string> FungsiDiizinkan = new(StringComparer.Ordinal)
    {
        "fn_ringkasan_bulanan",
        "st_centang_aksi",
        "st_delete_insiden", "st_delete_kegiatan", "st_delete_lokasi", "st_delete_pengguna",
        "st_insert_insiden", "st_insert_kegiatan", "st_insert_lokasi", "st_insert_pengguna",
        "st_select_aksi_rekomendasi", "st_select_ambang_wbgt", "st_select_checklist_harian", "st_select_insiden",
        "st_select_kegiatan", "st_select_kelompok_rentan", "st_select_kota_referensi", "st_select_lokasi",
        "st_select_pembacaan_cuaca", "st_select_pengguna", "st_select_pengguna_by_username", "st_select_pengguna_lengkap",
        "st_simpan_kelompok_rentan", "st_simpan_penilaian",
        "st_ubah_status_kegiatan",
        "st_update_insiden", "st_update_kegiatan", "st_update_lokasi", "st_update_password", "st_update_pengguna",
        "st_upsert_pembacaan_cuaca",
    };

    /// <summary>Melempar ArgumentException jika nama bukan salah satu fungsi yang diizinkan (dipanggil sebelum koneksi dibuka).</summary>
    public static void PastikanFungsiAman(string namaFungsi)
    {
        if (namaFungsi is null || !NamaFungsiAman().IsMatch(namaFungsi) || !FungsiDiizinkan.Contains(namaFungsi))
            throw new ArgumentException($"Nama fungsi tidak aman atau tidak diizinkan: '{namaFungsi}'.", nameof(namaFungsi));
    }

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

    /// <summary>
    /// SELECT * FROM fungsi(p_a => @p_a, ...) dan memetakan tiap baris. Jika pemetaan sebuah baris melempar
    /// <see cref="ArgumentException"/> (baris database yang tidak sesuai model), hasilnya <see cref="GalatDataException"/>
    /// "Data &lt;entitas&gt; id N di database tidak valid: …" (id dibaca dari kolom <c>id</c> bila ada).
    /// <paramref name="entitas"/> kosong = nama fungsi dipakai sebagai nama entitas.
    /// </summary>
    public async Task<List<TR>> JalankanFungsiAsync<TR>(string namaFungsi, Action<NpgsqlParameterCollection> isi,
        Func<NpgsqlDataReader, TR> peta, CancellationToken ct = default, string? entitas = null)
    {
        ArgumentNullException.ThrowIfNull(peta);
        try
        {
            await using var cmd = BuatPerintah($"SELECT * FROM {{0}}", namaFungsi, isi);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            var hasil = new List<TR>();
            while (await reader.ReadAsync(ct))
            {
                try
                {
                    hasil.Add(peta(reader));
                }
                catch (ArgumentException e)
                {
                    throw BarisTidakValid(entitas ?? namaFungsi, reader, e);
                }
            }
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

    private static GalatDataException BarisTidakValid(string entitas, NpgsqlDataReader reader, ArgumentException e)
    {
        string id = "";
        try
        {
            int kolom = reader.GetOrdinal("id");
            if (!reader.IsDBNull(kolom)) id = " id " + Convert.ToString(reader.GetValue(kolom), System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (Exception)
        {
            // kolom id tidak ada: pesan tanpa id
        }
        return new GalatDataException($"Data {entitas}{id} di database tidak valid: {e.Message}", e);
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
        PastikanFungsiAman(namaFungsi);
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
        try
        {
            if (_transaksi is not null) await _transaksi.DisposeAsync();
        }
        finally
        {
            // Koneksi harus kembali ke pool walau membuang transaksi (rollback) gagal.
            await _koneksi.DisposeAsync();
        }
    }
}
