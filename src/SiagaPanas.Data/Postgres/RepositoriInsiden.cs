using Npgsql;
using SiagaPanas.Core.Kontrak;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Data.Postgres;

internal sealed class RepositoriInsiden(PemanggilFungsi db) : RepositoriBasis<Insiden>(db), IRepositoriInsiden
{
    protected override string NamaEntitas => "Insiden";
    protected override string FungsiHapus => "st_delete_insiden";
    protected override int AmbilId(Insiden e) => e.Id;
    protected override void TetapkanId(Insiden e, int id) => e.Id = id;

    public override async Task<IReadOnlyList<Insiden>> SemuaAsync(CancellationToken ct = default) =>
        await JalankanFungsiAsync("st_select_insiden", p => p
            .Int("p_lokasi_id", null).Waktu("p_dari", null).Waktu("p_sampai", null).Int("p_id", null), Peta, ct);

    public override async Task<Insiden?> AmbilAsync(int id, CancellationToken ct = default)
    {
        var hasil = await JalankanFungsiAsync("st_select_insiden", p => p
            .Int("p_lokasi_id", null).Waktu("p_dari", null).Waktu("p_sampai", null).Int("p_id", id), Peta, ct);
        return hasil.Count == 0 ? null : hasil[0];
    }

    public async Task<IReadOnlyList<Insiden>> PerLokasiAsync(int lokasiId, DateTime dari, DateTime sampai, CancellationToken ct = default) =>
        await JalankanFungsiAsync("st_select_insiden", p => p
            .Int("p_lokasi_id", lokasiId).Waktu("p_dari", dari).Waktu("p_sampai", sampai).Int("p_id", null), Peta, ct);

    protected override Task<int> InsertInternalAsync(Insiden e, CancellationToken ct) =>
        SkalarAsync<int>("st_insert_insiden", p => p
            .Int("p_lokasi_id", e.LokasiId)
            .Waktu("p_waktu", e.Waktu)
            .Teks("p_kategori", KodeDb.KeDb(e.Kategori))
            .Int("p_jumlah_orang", e.JumlahOrang)
            .Teks("p_tindakan", e.Tindakan.Length == 0 ? null : e.Tindakan)
            .Int("p_dicatat_oleh", e.DicatatOleh), ct);

    // Fungsi SQL tidak memindahkan lokasi dan tidak mengubah pencatat awal: LokasiId dan DicatatOleh diabaikan saat update.
    protected override Task<int> UpdateInternalAsync(Insiden e, CancellationToken ct) =>
        SkalarAsync<int>("st_update_insiden", p => p
            .Int("p_id", e.Id)
            .Waktu("p_waktu", e.Waktu)
            .Teks("p_kategori", KodeDb.KeDb(e.Kategori))
            .Int("p_jumlah_orang", e.JumlahOrang)
            .Teks("p_tindakan", e.Tindakan.Length == 0 ? null : e.Tindakan), ct);

    private static Insiden Peta(NpgsqlDataReader r) =>
        new(r.Int("id"), r.Int("lokasi_id"), r.Waktu("waktu"), KodeDb.DariDb<KategoriInsiden>(r.Teks("kategori")),
            r.Int("jumlah_orang"), r.TeksN("tindakan") ?? "", r.IntN("dicatat_oleh"));
}
