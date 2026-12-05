using SiagaPanas.Core.Model;
using SiagaPanas.Data;

namespace SiagaPanas.Tests;

public class DataKegiatanTests
{
    private static DateTime Jam(int j) => DataDb.Hari.AddHours(j);

    [FaktaDb]
    public async Task Kegiatan_umum_tanpa_peserta_tersimpan_0_dan_kembali_null()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih);
        var k = new Kegiatan(0, l.Id, "Upacara", Jam(7), Jam(9), Intensitas.Ringan, true);

        int id = await db.Kegiatan.SimpanAsync(k);
        var dimuat = await db.Kegiatan.AmbilAsync(id);

        Assert.Equal(id, k.Id);
        Assert.NotNull(dimuat);
        Assert.Null(dimuat.JumlahPeserta);
        Assert.Null(dimuat.JenisOlahraga);
        Assert.Null(dimuat.ProfilPeserta);
        Assert.False(dimuat.AdalahOlahraga);
        Assert.Equal(Jam(7), dimuat.Mulai);
        Assert.Equal(Jam(9), dimuat.Selesai);
        Assert.Equal(DateTimeKind.Unspecified, dimuat.Mulai.Kind);
        Assert.Equal(Intensitas.Ringan, dimuat.Intensitas);
        Assert.True(dimuat.LuarRuang);
        Assert.Equal(StatusKegiatan.Terjadwal, dimuat.Status);
    }

    [FaktaDb]
    public async Task Kegiatan_olahraga_menyimpan_pasangan_jenis_dan_profil_serta_jumlah_peserta()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih, JenisLokasi.Olahraga);
        var k = new Kegiatan(0, l.Id, "Lari 10K", Jam(6), Jam(8), Intensitas.Berat, true,
            JenisOlahraga.Lari, ProfilPeserta.Terlatih, 25);

        int id = await db.Kegiatan.SimpanAsync(k);
        var dimuat = await db.Kegiatan.AmbilAsync(id);

        Assert.NotNull(dimuat);
        Assert.Equal(JenisOlahraga.Lari, dimuat.JenisOlahraga);
        Assert.Equal(ProfilPeserta.Terlatih, dimuat.ProfilPeserta);
        Assert.Equal(25, dimuat.JumlahPeserta);
        Assert.True(dimuat.AdalahOlahraga);
    }

    [FaktaDb]
    public async Task Olahraga_tanpa_profil_menjadi_BelumTerlatih_lalu_bisa_diubah_kembali_menjadi_umum()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih, JenisLokasi.Olahraga);
        var k = new Kegiatan(0, l.Id, "Futsal", Jam(15), Jam(17), Intensitas.Sedang, true, JenisOlahraga.SepakBola);
        int id = await db.Kegiatan.SimpanAsync(k);

        var a = await db.Kegiatan.AmbilAsync(id);
        Assert.Equal(ProfilPeserta.BelumTerlatih, a!.ProfilPeserta);

        k.JenisOlahraga = null; // kegiatan umum: pasangan ikut dikosongkan
        k.JumlahPeserta = 30;
        await db.Kegiatan.SimpanAsync(k);
        var b = await db.Kegiatan.AmbilAsync(id);
        Assert.Null(b!.JenisOlahraga);
        Assert.Null(b.ProfilPeserta);
        Assert.Equal(30, b.JumlahPeserta);
    }

    [FaktaDb]
    public async Task Update_mengubah_semua_kolom_dan_UbahStatus_hanya_status()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih);
        var k = new Kegiatan(0, l.Id, "Senam", Jam(6), Jam(7), Intensitas.Ringan, true);
        int id = await db.Kegiatan.SimpanAsync(k);

        k.Nama = "Senam Pagi";
        k.AturWaktu(Jam(5), Jam(8));
        k.Intensitas = Intensitas.Berat;
        k.LuarRuang = false;
        await db.Kegiatan.SimpanAsync(k);
        var a = await db.Kegiatan.AmbilAsync(id);
        Assert.Equal("Senam Pagi", a!.Nama);
        Assert.Equal(Jam(5), a.Mulai);
        Assert.Equal(Intensitas.Berat, a.Intensitas);
        Assert.False(a.LuarRuang);

        await db.Kegiatan.UbahStatusAsync(id, StatusKegiatan.Dipindah);
        var b = await db.Kegiatan.AmbilAsync(id);
        Assert.Equal(StatusKegiatan.Dipindah, b!.Status);
        Assert.Equal("Senam Pagi", b.Nama);

        await Assert.ThrowsAsync<DataTidakDitemukanException>(() => db.Kegiatan.UbahStatusAsync(int.MaxValue, StatusKegiatan.Selesai));
    }

    [FaktaDb]
    public async Task PerLokasi_memilih_kegiatan_yang_beririsan_dengan_rentang_setengah_terbuka()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih);
        var lain = await DataDb.BuatLokasiAsync(db, bersih);
        await db.Kegiatan.SimpanAsync(new Kegiatan(0, l.Id, "Pagi", Jam(8), Jam(10), Intensitas.Sedang, true));
        await db.Kegiatan.SimpanAsync(new Kegiatan(0, l.Id, "Siang", Jam(12), Jam(14), Intensitas.Sedang, true));
        await db.Kegiatan.SimpanAsync(new Kegiatan(0, lain.Id, "Lokasi Lain", Jam(8), Jam(10), Intensitas.Sedang, true));

        var semua = await db.Kegiatan.PerLokasiAsync(l.Id, Jam(0), Jam(24));
        Assert.Equal(["Pagi", "Siang"], semua.Select(x => x.Nama));

        // Selesai tepat di batas awal rentang tidak ikut: selesai > dari harus benar-benar lebih besar.
        var mulaiTepatSelesaiPagi = await db.Kegiatan.PerLokasiAsync(l.Id, Jam(10), Jam(12));
        Assert.Empty(mulaiTepatSelesaiPagi);

        var irisan = await db.Kegiatan.PerLokasiAsync(l.Id, Jam(9), Jam(13));
        Assert.Equal(2, irisan.Count);

        Assert.Single(await db.Kegiatan.PerLokasiAsync(l.Id, Jam(11), Jam(13)));
    }

    [FaktaDb]
    public async Task Hapus_dan_update_id_tidak_ada_melempar_DataTidakDitemukan()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih);
        var k = new Kegiatan(0, l.Id, "Sementara", Jam(8), Jam(9), Intensitas.Ringan, false);
        int id = await db.Kegiatan.SimpanAsync(k);

        await db.Kegiatan.HapusAsync(id);

        Assert.Null(await db.Kegiatan.AmbilAsync(id));
        await Assert.ThrowsAsync<DataTidakDitemukanException>(() => db.Kegiatan.SimpanAsync(k)); // Id sudah terisi: update
        await Assert.ThrowsAsync<DataTidakDitemukanException>(() => db.Kegiatan.HapusAsync(id));
    }

    [FaktaDb]
    public async Task Lokasi_induk_tidak_ada_ditolak_sebagai_GalatData()
    {
        await using var db = DataDb.Buka();
        var k = new Kegiatan(0, int.MaxValue, "Yatim", Jam(8), Jam(9), Intensitas.Ringan, false);

        var galat = await Assert.ThrowsAsync<GalatDataException>(() => db.Kegiatan.SimpanAsync(k));
        Assert.Contains("induk", galat.Message);
    }

    [FaktaDb]
    public async Task Waktu_UTC_ditolak_sebelum_menyentuh_database()
    {
        await using var db = DataDb.Buka();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            db.Kegiatan.PerLokasiAsync(1, DateTime.UtcNow, DateTime.UtcNow.AddHours(1)));
    }
}
