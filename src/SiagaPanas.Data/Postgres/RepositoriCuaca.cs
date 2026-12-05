using SiagaPanas.Core.Kontrak;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Data.Postgres;

internal sealed class RepositoriCuaca(PemanggilFungsi db) : IRepositoriCuaca
{
    public async Task UpsertAsync(int lokasiId, IEnumerable<PembacaanCuaca> pembacaan, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(pembacaan);
        var daftar = pembacaan.ToList();
        if (daftar.Count == 0) return;
        await db.SkalarAsync<int>("st_upsert_pembacaan_cuaca", p => p
            .Int("p_lokasi_id", lokasiId)
            .ArrWaktu("p_waktu", daftar.Select(x => x.Waktu).ToArray())
            .ArrDbl("p_suhu", daftar.Select(x => (double?)x.SuhuC).ToArray())
            .ArrDbl("p_kelembapan", daftar.Select(x => (double?)x.Kelembapan).ToArray())
            .ArrDbl("p_suhu_semu", daftar.Select(x => x.SuhuSemuC).ToArray())
            .ArrDbl("p_uv", daftar.Select(x => x.IndeksUv).ToArray()), ct);
    }

    public async Task<IReadOnlyList<PembacaanCuaca>> TerakhirAsync(int lokasiId, DateTime dari, DateTime sampai, CancellationToken ct = default) =>
        await db.JalankanFungsiAsync("st_select_pembacaan_cuaca", p => p
                .Int("p_lokasi_id", lokasiId).Waktu("p_dari", dari).Waktu("p_sampai", sampai),
            r => new PembacaanCuaca(r.Waktu("waktu"), r.Dbl("suhu_c"), r.Dbl("kelembapan"), r.DblN("suhu_semu_c"), r.DblN("indeks_uv")), ct);

    public async Task SimpanPenilaianAsync(int lokasiId, int? kegiatanId, IEnumerable<PenilaianRisiko> penilaian, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(penilaian);
        // Satu baris per (waktu, metode): jika ada ganda, yang terakhir menang (SQL tidak punya UNIQUE untuk itu).
        var daftar = penilaian
            .GroupBy(x => (x.Waktu, x.Metode))
            .Select(g => g.Last())
            .ToList();
        if (daftar.Count == 0) return;
        await db.SkalarAsync<int>("st_simpan_penilaian", p => p
            .Int("p_lokasi_id", lokasiId)
            .Int("p_kegiatan_id", kegiatanId)
            .ArrWaktu("p_waktu", daftar.Select(x => x.Waktu).ToArray())
            .ArrTeks("p_metode", daftar.Select(x => KodeDb.KeDb(x.Metode)).ToArray())
            .ArrDbl("p_nilai_c", daftar.Select(x => (double?)x.NilaiC).ToArray())
            .ArrSmallint("p_level_dasar", daftar.Select(x => KodeDb.KeAngka(x.LevelDasar)).ToArray())
            .ArrSmallint("p_level_efektif", daftar.Select(x => KodeDb.KeAngka(x.LevelEfektif)).ToArray()), ct);
    }
}
