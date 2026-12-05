using SiagaPanas.Core.Model;
using SiagaPanas.Data;

namespace SiagaPanas.Tests;

public class DataLokasiTests
{
    [FaktaDb]
    public async Task Lokasi_seed_termuat_dengan_jenis_dan_kelompok_rentannya()
    {
        await using var db = DataDb.Buka();
        var semua = await db.Lokasi.SemuaAsync();

        Assert.True(semua.Count >= 3);
        Assert.Contains(semua, l => l is Sekolah && l.PunyaKelompokRentan);
        Assert.Contains(semua, l => l is Puskesmas);
        Assert.Contains(semua, l => l is LokasiOlahraga);
    }

    [FaktaDb]
    public async Task Simpan_lalu_ambil_mengembalikan_data_dan_kelompok_rentan_yang_sama()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih, JenisLokasi.Puskesmas,
            [new KelompokRentan(KategoriRentan.Anak, 10), new KelompokRentan(KategoriRentan.Lansia, 5)]);

        var dimuat = await db.Lokasi.AmbilAsync(l.Id);

        Assert.NotNull(dimuat);
        Assert.IsType<Puskesmas>(dimuat);
        Assert.Equal(l.Nama, dimuat.Nama);
        Assert.Equal("Alamat uji", dimuat.Alamat);
        Assert.Equal(-7.8, dimuat.Koordinat.Lat);
        Assert.Equal(110.4, dimuat.Koordinat.Lon);
        Assert.Equal(2, dimuat.KelompokRentan.Count);
        Assert.Equal(10, dimuat.KelompokRentan.Single(k => k.Kategori == KategoriRentan.Anak).Jumlah);
        Assert.Equal(5, dimuat.KelompokRentan.Single(k => k.Kategori == KategoriRentan.Lansia).Jumlah);
    }

    [FaktaDb]
    public async Task Update_mengganti_seluruh_kelompok_rentan_dan_bisa_mengosongkannya()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih, JenisLokasi.Sekolah,
            [new KelompokRentan(KategoriRentan.Anak, 10), new KelompokRentan(KategoriRentan.Lansia, 5)]);

        l.Nama = "  Nama Baru Uji  ";
        l.Alamat = null;
        l.Koordinat = new Koordinat(-6.2, 106.8);
        l.AturKelompokRentan([new KelompokRentan(KategoriRentan.IbuHamil, 3)]);
        await db.Lokasi.SimpanAsync(l);

        var a = await db.Lokasi.AmbilAsync(l.Id);
        Assert.NotNull(a);
        Assert.Equal("Nama Baru Uji", a.Nama);
        Assert.Null(a.Alamat);
        Assert.Equal(-6.2, a.Koordinat.Lat);
        var satu = Assert.Single(a.KelompokRentan);
        Assert.Equal(KategoriRentan.IbuHamil, satu.Kategori);
        Assert.Equal(3, satu.Jumlah);

        l.AturKelompokRentan([]);
        await db.Lokasi.SimpanAsync(l);
        var b = await db.Lokasi.AmbilAsync(l.Id);
        Assert.NotNull(b);
        Assert.Empty(b.KelompokRentan);
        Assert.False(b.PunyaKelompokRentan);
    }

    [FaktaDb]
    public async Task Hapus_lokasi_menghilangkan_lokasi_dan_kelompok_rentannya()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih, JenisLokasi.TempatKerja, [new KelompokRentan(KategoriRentan.PekerjaLapangan, 7)]);

        await db.Lokasi.HapusAsync(l.Id);

        Assert.Null(await db.Lokasi.AmbilAsync(l.Id));
        await Assert.ThrowsAsync<DataTidakDitemukanException>(() => db.Lokasi.HapusAsync(l.Id));
    }

    [FaktaDb]
    public async Task Update_lokasi_yang_tidak_ada_melempar_DataTidakDitemukan_dan_tidak_menulis_kelompok()
    {
        await using var db = DataDb.Buka();
        var hantu = Lokasi.Buat(JenisLokasi.Sekolah, int.MaxValue, "Hantu", new Koordinat(0, 0), null);
        hantu.AturKelompokRentan([new KelompokRentan(KategoriRentan.Anak, 1)]);

        await Assert.ThrowsAsync<DataTidakDitemukanException>(() => db.Lokasi.SimpanAsync(hantu));
    }

    [FaktaDb]
    public async Task Nama_dengan_tanda_kutip_dan_SQL_tersimpan_apa_adanya_karena_terparameter()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = Lokasi.Buat(JenisLokasi.Sekolah, 0, "O'Brien'; DROP TABLE lokasi;--", new Koordinat(1, 1), "a\"b");
        int id = await db.Lokasi.SimpanAsync(l);
        bersih.Tambah(() => db.Lokasi.HapusAsync(id));

        var dimuat = await db.Lokasi.AmbilAsync(id);

        Assert.NotNull(dimuat);
        Assert.Equal("O'Brien'; DROP TABLE lokasi;--", dimuat.Nama);
        Assert.NotEmpty(await db.Lokasi.SemuaAsync());
    }
}
