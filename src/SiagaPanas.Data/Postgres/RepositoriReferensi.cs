using SiagaPanas.Core.Kontrak;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Data.Postgres;

internal sealed class RepositoriReferensi(PemanggilFungsi db) : IRepositoriReferensi
{
    public async Task<IReadOnlyList<AmbangWbgt>> AmbangWbgtAsync(CancellationToken ct = default) =>
        await db.JalankanFungsiAsync("st_select_ambang_wbgt", _ => { },
            r => new AmbangWbgt(KodeDb.DariDb<ProfilPeserta>(r.Teks("profil_peserta")),
                KodeDb.LevelDariAngka(r.Smallint("level")), r.Dbl("wbgt_min_c"), r.DblN("wbgt_max_c"), r.Teks("aksi_singkat")), ct, "Ambang WBGT");

    public async Task<IReadOnlyList<AksiRekomendasi>> AksiRekomendasiAsync(CancellationToken ct = default) =>
        await db.JalankanFungsiAsync("st_select_aksi_rekomendasi", p => p.Teks("p_jenis_lokasi", null).Smallint("p_level", null),
            r => new AksiRekomendasi(r.Int("id"), KodeDb.DariDb<JenisLokasi>(r.Teks("jenis_lokasi")),
                KodeDb.LevelDariAngka(r.Smallint("level")), r.Int("urutan"), r.Teks("teks"), r.TeksN("sumber")), ct, "Aksi rekomendasi");

    public async Task<IReadOnlyList<KotaReferensi>> KotaReferensiAsync(CancellationToken ct = default) =>
        await db.JalankanFungsiAsync("st_select_kota_referensi", _ => { },
            r => new KotaReferensi(r.Int("id"), r.Teks("nama"), r.Teks("provinsi"), new Koordinat(r.Dbl("lat"), r.Dbl("lon"))), ct, "Kota referensi");
}
