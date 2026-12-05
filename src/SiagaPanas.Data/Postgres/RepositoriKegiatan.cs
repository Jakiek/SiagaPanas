using Npgsql;
using SiagaPanas.Core.Kontrak;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Data.Postgres;

internal sealed class RepositoriKegiatan(PemanggilFungsi db) : RepositoriBasis<Kegiatan>(db), IRepositoriKegiatan
{
    protected override string NamaEntitas => "Kegiatan";
    protected override string FungsiHapus => "st_delete_kegiatan";
    protected override int AmbilId(Kegiatan e) => e.Id;
    protected override void TetapkanId(Kegiatan e, int id) => e.Id = id;

    protected override void Validasi(Kegiatan e)
    {
        base.Validasi(e);
        // Sama dengan CHECK ck_kegiatan_olahraga_lengkap: jenis olahraga dan profil terisi bersama.
        if ((e.JenisOlahraga is null) != (e.ProfilPeserta is null))
            throw new GalatDataException("Jenis olahraga dan profil peserta harus diisi bersama atau dikosongkan bersama.");
    }

    public override async Task<IReadOnlyList<Kegiatan>> SemuaAsync(CancellationToken ct = default) =>
        await JalankanFungsiAsync("st_select_kegiatan", p => p
            .Int("p_lokasi_id", null).Waktu("p_dari", null).Waktu("p_sampai", null).Int("p_id", null), Peta, ct);

    public override async Task<Kegiatan?> AmbilAsync(int id, CancellationToken ct = default)
    {
        var hasil = await JalankanFungsiAsync("st_select_kegiatan", p => p
            .Int("p_lokasi_id", null).Waktu("p_dari", null).Waktu("p_sampai", null).Int("p_id", id), Peta, ct);
        return hasil.Count == 0 ? null : hasil[0];
    }

    public async Task<IReadOnlyList<Kegiatan>> PerLokasiAsync(int lokasiId, DateTime dari, DateTime sampai, CancellationToken ct = default) =>
        await JalankanFungsiAsync("st_select_kegiatan", p => p
            .Int("p_lokasi_id", lokasiId).Waktu("p_dari", dari).Waktu("p_sampai", sampai).Int("p_id", null), Peta, ct);

    public async Task UbahStatusAsync(int id, StatusKegiatan status, CancellationToken ct = default)
    {
        int n = await SkalarAsync<int>("st_ubah_status_kegiatan", p => p
            .Int("p_id", id).Teks("p_status", KodeDb.KeDb(status)), ct);
        if (n == 0) throw TidakDitemukan(id);
    }

    protected override Task<int> InsertInternalAsync(Kegiatan e, CancellationToken ct) =>
        SkalarAsync<int>("st_insert_kegiatan", p => TulisIsi(p, e), ct);

    protected override Task<int> UpdateInternalAsync(Kegiatan e, CancellationToken ct) =>
        SkalarAsync<int>("st_update_kegiatan", p => TulisIsi(p.Int("p_id", e.Id), e), ct);

    // JumlahPeserta null (belum diisi) disimpan 0; kolom database NOT NULL DEFAULT 0.
    private static void TulisIsi(NpgsqlParameterCollection p, Kegiatan e) => p
        .Int("p_lokasi_id", e.LokasiId)
        .Teks("p_nama", e.Nama)
        .Waktu("p_mulai", e.Mulai)
        .Waktu("p_selesai", e.Selesai)
        .Teks("p_intensitas", KodeDb.KeDb(e.Intensitas))
        .Bool("p_luar_ruang", e.LuarRuang)
        .Teks("p_jenis_olahraga", e.JenisOlahraga is { } j ? KodeDb.KeDb(j) : null)
        .Teks("p_profil_peserta", e.ProfilPeserta is { } f ? KodeDb.KeDb(f) : null)
        .Int("p_jumlah_peserta", e.JumlahPeserta ?? 0)
        .Teks("p_status", KodeDb.KeDb(e.Status));

    private static Kegiatan Peta(NpgsqlDataReader r)
    {
        string? jenis = r.TeksN("jenis_olahraga");
        string? profil = r.TeksN("profil_peserta");
        int peserta = r.Int("jumlah_peserta");
        return new Kegiatan(r.Int("id"), r.Int("lokasi_id"), r.Teks("nama"), r.Waktu("mulai"), r.Waktu("selesai"),
            KodeDb.DariDb<Intensitas>(r.Teks("intensitas")), r.Bool("luar_ruang"),
            jenis is null ? null : KodeDb.DariDb<JenisOlahraga>(jenis),
            profil is null ? null : KodeDb.DariDb<ProfilPeserta>(profil),
            peserta == 0 ? null : peserta,
            KodeDb.DariDb<StatusKegiatan>(r.Teks("status")));
    }
}
