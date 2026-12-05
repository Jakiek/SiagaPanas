using SiagaPanas.Core.Model;
using SiagaPanas.Data;

namespace SiagaPanas.Tests;

public class DataChecklistTests
{
    private static readonly DateOnly Tanggal = DateOnly.FromDateTime(DataDb.Hari);

    [FaktaDb]
    public async Task Harian_hanya_memuat_aksi_level_yang_tepat_untuk_jenis_lokasi()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih, JenisLokasi.Sekolah);
        var katalog = await db.Referensi.AksiRekomendasiAsync();

        var level2 = await db.Checklist.HarianAsync(l.Id, Tanggal, LevelRisiko.SangatWaspada);
        var level3 = await db.Checklist.HarianAsync(l.Id, Tanggal, LevelRisiko.Bahaya);
        var aman = await db.Checklist.HarianAsync(l.Id, Tanggal, LevelRisiko.Aman);

        var harapan2 = katalog.Where(a => a.JenisLokasi == JenisLokasi.Sekolah && a.Level == LevelRisiko.SangatWaspada)
            .OrderBy(a => a.Urutan).Select(a => a.Teks).ToList();
        Assert.NotEmpty(harapan2);
        Assert.Equal(harapan2, level2.Select(i => i.Teks));
        Assert.All(level2, i => { Assert.False(i.Selesai); Assert.Null(i.DicentangOleh); Assert.Null(i.WaktuCentang); });
        Assert.Empty(level2.Select(i => i.AksiId).Intersect(level3.Select(i => i.AksiId)));
        Assert.Empty(aman);
    }

    [FaktaDb]
    public async Task Centang_dan_batal_centang_mencatat_siapa_dan_kapan()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih, JenisLokasi.Sekolah);
        var admin = await DataDb.AdminSeedAsync(db);
        var awal = await db.Checklist.HarianAsync(l.Id, Tanggal, LevelRisiko.Bahaya);
        Assert.True(awal.Count >= 2);

        await db.Checklist.CentangAsync(l.Id, Tanggal, awal[0].AksiId, true, admin.Id);

        var setelah = await db.Checklist.HarianAsync(l.Id, Tanggal, LevelRisiko.Bahaya);
        Assert.True(setelah[0].Selesai);
        Assert.Equal(admin.Nama, setelah[0].DicentangOleh);
        Assert.NotNull(setelah[0].WaktuCentang);
        Assert.False(setelah[1].Selesai);
        Assert.Equal(awal.Select(i => i.AksiId), setelah.Select(i => i.AksiId));

        // Centang ulang (upsert) tidak menggandakan baris.
        await db.Checklist.CentangAsync(l.Id, Tanggal, awal[0].AksiId, true, admin.Id);
        Assert.Equal(awal.Count, (await db.Checklist.HarianAsync(l.Id, Tanggal, LevelRisiko.Bahaya)).Count);

        await db.Checklist.CentangAsync(l.Id, Tanggal, awal[0].AksiId, false, admin.Id);
        var batal = await db.Checklist.HarianAsync(l.Id, Tanggal, LevelRisiko.Bahaya);
        Assert.False(batal[0].Selesai);
        Assert.Null(batal[0].DicentangOleh);
        Assert.Null(batal[0].WaktuCentang);

        // Tanggal lain tidak terpengaruh.
        var besok = await db.Checklist.HarianAsync(l.Id, Tanggal.AddDays(1), LevelRisiko.Bahaya);
        Assert.All(besok, i => Assert.False(i.Selesai));
    }

    [FaktaDb]
    public async Task Centang_aksi_jenis_lain_atau_id_tidak_ada_ditolak_sebagai_GalatData()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var sekolah = await DataDb.BuatLokasiAsync(db, bersih, JenisLokasi.Sekolah);
        var admin = await DataDb.AdminSeedAsync(db);
        var katalog = await db.Referensi.AksiRekomendasiAsync();
        var aksiPuskesmas = katalog.First(a => a.JenisLokasi == JenisLokasi.Puskesmas);

        var salahJenis = await Assert.ThrowsAsync<GalatDataException>(() =>
            db.Checklist.CentangAsync(sekolah.Id, Tanggal, aksiPuskesmas.Id, true, admin.Id));
        Assert.Contains("tidak valid", salahJenis.Message);

        await Assert.ThrowsAsync<GalatDataException>(() =>
            db.Checklist.CentangAsync(int.MaxValue, Tanggal, aksiPuskesmas.Id, true, admin.Id));
        await Assert.ThrowsAsync<GalatDataException>(() =>
            db.Checklist.CentangAsync(sekolah.Id, Tanggal, int.MaxValue, true, admin.Id));
    }
}
