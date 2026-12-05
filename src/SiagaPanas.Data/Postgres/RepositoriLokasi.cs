using SiagaPanas.Core.Kontrak;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Data.Postgres;

internal sealed class RepositoriLokasi(PemanggilFungsi db) : RepositoriBasis<Lokasi>(db), IRepositoriLokasi
{
    private sealed record BarisLokasi(int Id, string Nama, JenisLokasi Jenis, string? Alamat, double Lat, double Lon);

    protected override string NamaEntitas => "Lokasi";
    protected override string FungsiHapus => "st_delete_lokasi";
    protected override int AmbilId(Lokasi e) => e.Id;
    protected override void TetapkanId(Lokasi e, int id) => e.Id = id;

    public override async Task<IReadOnlyList<Lokasi>> SemuaAsync(CancellationToken ct = default)
    {
        await using var s = await BukaKoneksiAsync(false, ct);
        var baris = await s.JalankanFungsiAsync("st_select_lokasi", p => p.Int("p_id", null), PetaBaris, ct, NamaEntitas);
        var rentan = await MuatRentanAsync(s, null, ct);
        return baris.Select(b => Rakit(b, rentan)).ToList();
    }

    public override async Task<Lokasi?> AmbilAsync(int id, CancellationToken ct = default)
    {
        await using var s = await BukaKoneksiAsync(false, ct);
        var baris = await s.JalankanFungsiAsync("st_select_lokasi", p => p.Int("p_id", id), PetaBaris, ct, NamaEntitas);
        if (baris.Count == 0) return null;
        var rentan = await MuatRentanAsync(s, id, ct);
        return Rakit(baris[0], rentan);
    }

    protected override async Task<int> InsertInternalAsync(Lokasi e, CancellationToken ct)
    {
        await using var s = await BukaKoneksiAsync(true, ct);
        int id = await s.SkalarAsync<int>("st_insert_lokasi", p => p
            .Teks("p_nama", e.Nama)
            .Teks("p_jenis", KodeDb.KeDb(e.Jenis))
            .Teks("p_alamat", e.Alamat)
            .Dbl("p_lat", e.Koordinat.Lat)
            .Dbl("p_lon", e.Koordinat.Lon), ct);
        await SimpanRentanAsync(s, id, e, ct);
        await s.KomitAsync(ct);
        return id;
    }

    protected override async Task<int> UpdateInternalAsync(Lokasi e, CancellationToken ct)
    {
        await using var s = await BukaKoneksiAsync(true, ct);
        int n = await s.SkalarAsync<int>("st_update_lokasi", p => p
            .Int("p_id", e.Id)
            .Teks("p_nama", e.Nama)
            .Teks("p_jenis", KodeDb.KeDb(e.Jenis))
            .Teks("p_alamat", e.Alamat)
            .Dbl("p_lat", e.Koordinat.Lat)
            .Dbl("p_lon", e.Koordinat.Lon), ct);
        if (n == 0) return 0; // transaksi di-rollback saat dibuang
        await SimpanRentanAsync(s, e.Id, e, ct);
        await s.KomitAsync(ct);
        return n;
    }

    private static Task SimpanRentanAsync(SesiDb s, int lokasiId, Lokasi e, CancellationToken ct)
    {
        string[] kategori = e.KelompokRentan.Select(k => KodeDb.KeDb(k.Kategori)).ToArray();
        int[] jumlah = e.KelompokRentan.Select(k => k.Jumlah).ToArray();
        return s.SkalarAsync<int>("st_simpan_kelompok_rentan", p => p
            .Int("p_lokasi_id", lokasiId)
            .ArrTeks("p_kategori", kategori)
            .ArrInt("p_jumlah", jumlah), ct);
    }

    private static BarisLokasi PetaBaris(Npgsql.NpgsqlDataReader r) =>
        new(r.Int("id"), r.Teks("nama"), KodeDb.DariDb<JenisLokasi>(r.Teks("jenis")), r.TeksN("alamat"),
            r.Dbl("lat"), r.Dbl("lon"));

    private static Task<List<(int LokasiId, KelompokRentan Kelompok)>> MuatRentanAsync(SesiDb s, int? lokasiId, CancellationToken ct) =>
        s.JalankanFungsiAsync("st_select_kelompok_rentan", p => p.Int("p_lokasi_id", lokasiId),
            r => (r.Int("lokasi_id"), new KelompokRentan(KodeDb.DariDb<KategoriRentan>(r.Teks("kategori")), r.Int("jumlah"))), ct,
            "Kelompok rentan");

    private static Lokasi Rakit(BarisLokasi b, List<(int LokasiId, KelompokRentan Kelompok)> rentan)
    {
        try
        {
            var lokasi = Lokasi.Buat(b.Jenis, b.Id, b.Nama, new Koordinat(b.Lat, b.Lon), b.Alamat);
            lokasi.AturKelompokRentan(rentan.Where(x => x.LokasiId == b.Id).Select(x => x.Kelompok));
            return lokasi;
        }
        catch (ArgumentException e)
        {
            throw new GalatDataException($"Data Lokasi id {b.Id} di database tidak valid: {e.Message}", e);
        }
    }
}
