using SiagaPanas.Core.Kontrak;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Data.Postgres;

internal sealed class RepositoriLaporan(PemanggilFungsi db) : IRepositoriLaporan
{
    /// <summary>
    /// Ringkasan satu lokasi pada satu bulan. HariPerLevel selalu memuat kelima level (0 jika tidak ada);
    /// "hari tanpa data" dari fungsi SQL tidak ada di <see cref="RingkasanBulanan"/> sehingga tidak dikembalikan.
    /// </summary>
    public async Task<RingkasanBulanan> RingkasanBulananAsync(int lokasiId, int tahun, int bulan, CancellationToken ct = default)
    {
        var baris = await db.JalankanFungsiAsync("fn_ringkasan_bulanan",
            p => p.Int("p_lokasi_id", lokasiId).Int("p_tahun", tahun).Int("p_bulan", bulan),
            r => new RingkasanBulanan(lokasiId, tahun, bulan,
                new Dictionary<LevelRisiko, int>
                {
                    [LevelRisiko.Aman] = r.Int("hari_aman"),
                    [LevelRisiko.Waspada] = r.Int("hari_waspada"),
                    [LevelRisiko.SangatWaspada] = r.Int("hari_sangat_waspada"),
                    [LevelRisiko.Bahaya] = r.Int("hari_bahaya"),
                    [LevelRisiko.BahayaEkstrem] = r.Int("hari_ekstrem"),
                },
                r.Int("jumlah_insiden"), r.Int("orang_terdampak"), r.Int("kegiatan_dipindah"), r.Int("kegiatan_dibatalkan")), ct, "Ringkasan bulanan");
        return baris.Count == 1 ? baris[0] : throw new GalatDataException("Fungsi ringkasan bulanan tidak mengembalikan satu baris.");
    }
}
