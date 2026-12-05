using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Model;
using SiagaPanas.Core.Penilaian;

namespace SiagaPanas.App.Ui.Halaman.Dashboard;

/// <summary>
/// Satu baris daftar kegiatan bermasalah. <paramref name="Hasil"/> null jika cek cuaca gagal (cuaca tidak tersedia);
/// itu diperlakukan sama dengan data tidak lengkap, bukan "aman".
/// </summary>
internal sealed record BarisKegiatan(Kegiatan Kegiatan, HasilCekKegiatan? Hasil)
{
    public bool Bentrok => Hasil is { Bentrok: true };
    public bool DataLengkap => Hasil is { DataLengkap: true };
}

/// <summary>Memeriksa kegiatan luar ruang 7 hari ke depan di satu lokasi lewat <see cref="LayananRisiko.CekKegiatanAsync"/>.</summary>
internal static class PemeriksaKegiatanMendatang
{
    private const int HariKeDepan = 7;
    private const int MaksParalel = 4;

    /// <summary>
    /// Hanya mengembalikan kegiatan yang bentrok dan/atau datanya belum lengkap, urut waktu mulai.
    /// Kegiatan dalam ruang dan yang dibatalkan dilewati. Kegagalan satu kegiatan tidak menggagalkan yang lain.
    /// </summary>
    public static async Task<IReadOnlyList<BarisKegiatan>> PeriksaAsync(KonteksAplikasi konteks, Lokasi lokasi, DateTime sekarangWib,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(konteks);
        ArgumentNullException.ThrowIfNull(lokasi);

        var risiko = konteks.Risiko; // dibaca segar; diganti saat mode data contoh berubah
        var daftar = await konteks.Db.Kegiatan.PerLokasiAsync(lokasi.Id, sekarangWib, sekarangWib.AddDays(HariKeDepan), ct);
        var perlu = daftar.Where(k => k.LuarRuang && k.Status != StatusKegiatan.Dibatalkan).OrderBy(k => k.Mulai).ToList();
        if (perlu.Count == 0) return [];

        using var gerbang = new SemaphoreSlim(MaksParalel);
        var tugas = perlu.Select(async k =>
        {
            await gerbang.WaitAsync(ct);
            try
            {
                return new BarisKegiatan(k, await CekAsync(risiko, k, lokasi, ct));
            }
            finally
            {
                gerbang.Release();
            }
        });
        var hasil = await Task.WhenAll(tugas);
        return hasil.Where(b => b.Bentrok || !b.DataLengkap).OrderBy(b => b.Kegiatan.Mulai).ToList();
    }

    private static async Task<HasilCekKegiatan?> CekAsync(LayananRisiko risiko, Kegiatan kegiatan, Lokasi lokasi, CancellationToken ct)
    {
        try
        {
            return await risiko.CekKegiatanAsync(kegiatan, lokasi, ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (GalatCuacaException ex)
        {
            PencatatGalat.Catat($"Cek kegiatan {kegiatan.Id} gagal (cuaca tidak tersedia)", ex);
            return null;
        }
        catch (Exception ex)
        {
            PencatatGalat.Catat($"Cek kegiatan {kegiatan.Id} gagal", ex);
            return null;
        }
    }
}
