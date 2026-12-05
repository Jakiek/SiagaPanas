using SiagaPanas.Core.Kontrak;
using SiagaPanas.Core.Layanan;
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
            .ArrDbl("p_uv", daftar.Select(x => x.IndeksUv).ToArray())
            .ArrDbl("p_radiasi", daftar.Select(x => x.RadiasiLangsung).ToArray()), ct);
    }

    /// <summary>
    /// Pembacaan dalam [dari, sampai). Baris yang tidak memenuhi aturan model (suhu/kelembapan di luar jangkauan, nilai
    /// opsional NaN/Infinity) dilewati dan dicatat di log, supaya satu baris rusak tidak menggagalkan seluruh daftar.
    /// </summary>
    public async Task<IReadOnlyList<PembacaanCuaca>> TerakhirAsync(int lokasiId, DateTime dari, DateTime sampai, CancellationToken ct = default)
    {
        var baris = await db.JalankanFungsiAsync("st_select_pembacaan_cuaca", p => p
                .Int("p_lokasi_id", lokasiId).Waktu("p_dari", dari).Waktu("p_sampai", sampai),
            r => PetaAtauLewati(lokasiId, r.Waktu("waktu"), r.Dbl("suhu_c"), r.Dbl("kelembapan"), r.DblN("suhu_semu_c"), r.DblN("indeks_uv"),
                r.DblN("radiasi_langsung")),
            ct, "Pembacaan cuaca");
        return baris.OfType<PembacaanCuaca>().ToList();
    }

    /// <summary>Null (dan dicatat ke log) jika nilai mentah tidak boleh membentuk <see cref="PembacaanCuaca"/>.</summary>
    internal static PembacaanCuaca? PetaAtauLewati(int lokasiId, DateTime waktu, double suhuC, double rh, double? suhuSemuC, double? indeksUv,
        double? radiasiLangsung = null)
    {
        string? alasan = null;
        if (!PembacaanCuaca.SuhuDanKelembapanValid(suhuC, rh)) alasan = "suhu atau kelembapan di luar jangkauan";
        else if (suhuSemuC is { } s && !double.IsFinite(s)) alasan = "suhu semu bukan angka hingga";
        else if (indeksUv is { } u && !double.IsFinite(u)) alasan = "indeks UV bukan angka hingga";
        else if (radiasiLangsung is { } d && (!double.IsFinite(d) || d < 0)) alasan = "radiasi langsung tidak valid";
        if (alasan is null)
        {
            try
            {
                return new PembacaanCuaca(waktu, suhuC, rh, suhuSemuC, indeksUv, radiasiLangsung);
            }
            catch (ArgumentException e)
            {
                alasan = e.Message;
            }
        }
        PencatatGalat.Catat($"Pembacaan cuaca di database dilewati (lokasi {lokasiId}, waktu {waktu:yyyy-MM-dd HH:mm}): {alasan}. " +
                            $"suhu={suhuC}, kelembapan={rh}, suhu_semu={suhuSemuC}, uv={indeksUv}");
        return null;
    }

    public async Task SimpanPenilaianAsync(int lokasiId, int? kegiatanId, IEnumerable<PenilaianRisiko> penilaian, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(penilaian);
        // Pasangan (waktu, metode) ganda dalam satu panggilan: yang terakhir menang; diselesaikan atomik di SQL
        // (DISTINCT ON + ON CONFLICT pada ux_penilaian_risiko), jadi tidak ada langkah baca-lalu-tulis di sini.
        var daftar = penilaian.ToList();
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
