using SiagaPanas.Core.Kontrak;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Data.Postgres;

internal sealed class RepositoriChecklist(PemanggilFungsi db) : IRepositoriChecklist
{
    /// <summary>Aksi untuk jenis lokasi pada level TEPAT sama (bukan kumulatif), beserta status centang pada tanggal itu.</summary>
    public async Task<IReadOnlyList<ItemChecklist>> HarianAsync(int lokasiId, DateOnly tanggal, LevelRisiko level, CancellationToken ct = default) =>
        await db.JalankanFungsiAsync("st_select_checklist_harian", p => p
                .Int("p_lokasi_id", lokasiId).Tanggal("p_tanggal", tanggal).Smallint("p_level", KodeDb.KeAngka(level)),
            r => new ItemChecklist(lokasiId, tanggal, r.Int("aksi_id"), r.Teks("teks"), r.Bool("selesai"),
                r.TeksN("dicentang_oleh"), r.WaktuN("waktu_centang")), ct, "Item checklist");

    public async Task CentangAsync(int lokasiId, DateOnly tanggal, int aksiId, bool selesai, int penggunaId, CancellationToken ct = default) =>
        await db.SkalarAsync<int>("st_centang_aksi", p => p
            .Int("p_lokasi_id", lokasiId).Tanggal("p_tanggal", tanggal).Int("p_aksi_id", aksiId)
            .Bool("p_selesai", selesai).Int("p_pengguna_id", penggunaId), ct);
}
