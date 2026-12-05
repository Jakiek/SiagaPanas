using SiagaPanas.Core.Model;
using SiagaPanas.Data;

namespace SiagaPanas.Tests;

public class DataInsidenTests
{
    private static DateTime Jam(int j) => DataDb.Hari.AddHours(j);

    [FaktaDb]
    public async Task Simpan_ambil_dan_kueri_rentang_mengembalikan_terbaru_dulu()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih);
        var admin = await DataDb.AdminSeedAsync(db);
        await db.Insiden.SimpanAsync(new Insiden(0, l.Id, Jam(10), KategoriInsiden.Pingsan, 1, "Dibawa ke UKS", admin.Id));
        await db.Insiden.SimpanAsync(new Insiden(0, l.Id, Jam(12), KategoriInsiden.Dehidrasi, 2, "Minum oralit"));
        await db.Insiden.SimpanAsync(new Insiden(0, l.Id, Jam(14), KategoriInsiden.HeatStroke, 1, ""));

        var rentang = await db.Insiden.PerLokasiAsync(l.Id, Jam(10), Jam(14)); // [10, 14): 14 tidak ikut

        Assert.Equal([KategoriInsiden.Dehidrasi, KategoriInsiden.Pingsan], rentang.Select(i => i.Kategori));
        var pingsan = rentang[1];
        Assert.Equal("Dibawa ke UKS", pingsan.Tindakan);
        Assert.Equal(admin.Id, pingsan.DicatatOleh);
        Assert.Equal(Jam(10), pingsan.Waktu);
        Assert.Null(rentang[0].DicatatOleh);
        Assert.Equal(3, (await db.Insiden.PerLokasiAsync(l.Id, Jam(0), Jam(24))).Count);
        Assert.Empty(await db.Insiden.PerLokasiAsync(l.Id, Jam(15), Jam(24)));
    }

    [FaktaDb]
    public async Task Tindakan_kosong_kembali_sebagai_string_kosong_bukan_null()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih);
        int id = await db.Insiden.SimpanAsync(new Insiden(0, l.Id, Jam(9), KategoriInsiden.KramPanas, 1, ""));

        var dimuat = await db.Insiden.AmbilAsync(id);

        Assert.NotNull(dimuat);
        Assert.Equal("", dimuat.Tindakan);
    }

    [FaktaDb]
    public async Task Update_mengubah_isi_tetapi_tidak_memindahkan_lokasi_atau_pencatat()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih);
        var lain = await DataDb.BuatLokasiAsync(db, bersih);
        var admin = await DataDb.AdminSeedAsync(db);
        var i = new Insiden(0, l.Id, Jam(9), KategoriInsiden.Pingsan, 1, "awal", admin.Id);
        int id = await db.Insiden.SimpanAsync(i);

        i.Kategori = KategoriInsiden.KelelahanPanas;
        i.JumlahOrang = 4;
        i.Tindakan = "dievakuasi";
        i.Waktu = Jam(11);
        i.LokasiId = lain.Id;
        i.DicatatOleh = null;
        await db.Insiden.SimpanAsync(i);

        var dimuat = await db.Insiden.AmbilAsync(id);
        Assert.NotNull(dimuat);
        Assert.Equal(KategoriInsiden.KelelahanPanas, dimuat.Kategori);
        Assert.Equal(4, dimuat.JumlahOrang);
        Assert.Equal("dievakuasi", dimuat.Tindakan);
        Assert.Equal(Jam(11), dimuat.Waktu);
        Assert.Equal(l.Id, dimuat.LokasiId);
        Assert.Equal(admin.Id, dimuat.DicatatOleh);
    }

    [FaktaDb]
    public async Task Hapus_dan_update_id_tidak_ada_melempar_DataTidakDitemukan()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih);
        var i = new Insiden(0, l.Id, Jam(9), KategoriInsiden.Lainnya, 1, "x");
        int id = await db.Insiden.SimpanAsync(i);

        await db.Insiden.HapusAsync(id);

        Assert.Null(await db.Insiden.AmbilAsync(id));
        await Assert.ThrowsAsync<DataTidakDitemukanException>(() => db.Insiden.SimpanAsync(i));
        await Assert.ThrowsAsync<DataTidakDitemukanException>(() => db.Insiden.HapusAsync(id));
    }

    [FaktaDb]
    public async Task Seed_memuat_insiden_demo()
    {
        await using var db = DataDb.Buka();
        Assert.NotEmpty(await db.Insiden.SemuaAsync());
    }
}
