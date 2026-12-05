using Npgsql;
using SiagaPanas.Core.Model;
using SiagaPanas.Data;

namespace SiagaPanas.Tests;

/// <summary>
/// Fakta yang membutuhkan database PostgreSQL sungguhan. Dilewati (Skip) jika env SIAGAPANAS_TES_DB kosong,
/// sehingga CI tanpa database tetap hijau.
/// </summary>
public sealed class FaktaDbAttribute : FactAttribute
{
    public FaktaDbAttribute()
    {
        if (string.IsNullOrWhiteSpace(DataDb.ConnectionString))
            Skip = "SIAGAPANAS_TES_DB tidak diset (tes integrasi database dilewati).";
    }
}

internal static class DataDb
{
    public static string? ConnectionString => Environment.GetEnvironmentVariable("SIAGAPANAS_TES_DB");

    public static BasisData Buka() => new(ConnectionString!);

    /// <summary>Connection string yang sama dengan sebagian bagian diganti.</summary>
    public static string Ubah(Action<NpgsqlConnectionStringBuilder> ubah)
    {
        var b = new NpgsqlConnectionStringBuilder(ConnectionString);
        ubah(b);
        return b.ConnectionString;
    }

    public static string Unik(string awalan) => awalan + Guid.NewGuid().ToString("N")[..12];

    /// <summary>Tanggal tetap jauh dari data seed (seed relatif terhadap hari ini): 10 Mei 2031.</summary>
    public static readonly DateTime Hari = new(2031, 5, 10);

    public static async Task<Lokasi> BuatLokasiAsync(BasisData db, Pembersih bersih, JenisLokasi jenis = JenisLokasi.Sekolah,
        IEnumerable<KelompokRentan>? rentan = null)
    {
        var l = Lokasi.Buat(jenis, 0, Unik("UJI-"), new Koordinat(-7.8, 110.4), "Alamat uji");
        if (rentan is not null) l.AturKelompokRentan(rentan);
        int id = await db.Lokasi.SimpanAsync(l);
        bersih.Tambah(() => db.Lokasi.HapusAsync(id)); // CASCADE membersihkan kegiatan, cuaca, penilaian, insiden, checklist
        return l;
    }

    public static async Task<Pengguna> AdminSeedAsync(BasisData db) =>
        await db.Pengguna.CariUsernameAsync("admin") ?? throw new InvalidOperationException("Seed admin tidak ada; jalankan alat/siapkan-db.sh.");
}

/// <summary>Menjalankan aksi pembersihan (urutan terbalik) saat dibuang; galat "tidak ditemukan" diabaikan.</summary>
internal sealed class Pembersih : IAsyncDisposable
{
    private readonly List<Func<Task>> _aksi = [];

    public void Tambah(Func<Task> aksi) => _aksi.Add(aksi);

    public async ValueTask DisposeAsync()
    {
        for (int i = _aksi.Count - 1; i >= 0; i--)
        {
            try { await _aksi[i](); }
            catch (DataTidakDitemukanException) { }
        }
    }
}
