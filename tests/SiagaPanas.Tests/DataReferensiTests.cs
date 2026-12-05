using SiagaPanas.Core.Model;
using SiagaPanas.Core.Penilaian;

namespace SiagaPanas.Tests;

public class DataReferensiTests
{
    [FaktaDb]
    public async Task Ambang_WBGT_di_database_sama_dengan_AmbangWbgtBawaan()
    {
        await using var db = DataDb.Buka();
        var dariDb = await db.Referensi.AmbangWbgtAsync();

        Assert.Equal(10, dariDb.Count);
        var urut = (IEnumerable<AmbangWbgt> a) => a.OrderBy(x => x.Profil).ThenBy(x => x.Level).ToList();
        var harapan = urut(AmbangWbgtBawaan.Tabel);
        var nyata = urut(dariDb);
        Assert.Equal(harapan.Count, nyata.Count);
        for (int i = 0; i < harapan.Count; i++)
        {
            Assert.Equal(harapan[i].Profil, nyata[i].Profil);
            Assert.Equal(harapan[i].Level, nyata[i].Level);
            Assert.Equal(harapan[i].MinC, nyata[i].MinC);
            Assert.Equal(harapan[i].MaxC, nyata[i].MaxC);
            Assert.Equal(harapan[i].AksiSingkat, nyata[i].AksiSingkat);
        }
    }

    [FaktaDb]
    public async Task Ambang_WBGT_tiap_profil_punya_lima_pita_yang_bersambung()
    {
        await using var db = DataDb.Buka();
        foreach (var profil in Enum.GetValues<ProfilPeserta>())
        {
            var pita = (await db.Referensi.AmbangWbgtAsync()).Where(a => a.Profil == profil).OrderBy(a => a.Level).ToList();
            Assert.Equal(5, pita.Count);
            Assert.Equal(0.0, pita[0].MinC);
            Assert.Null(pita[^1].MaxC);
            for (int i = 1; i < pita.Count; i++)
                Assert.Equal(Math.Round(pita[i - 1].MaxC!.Value + 0.1, 1), pita[i].MinC);
        }
    }

    [FaktaDb]
    public async Task Katalog_aksi_berjumlah_51_dan_tanpa_level_Aman()
    {
        await using var db = DataDb.Buka();
        var aksi = await db.Referensi.AksiRekomendasiAsync();

        Assert.Equal(51, aksi.Count);
        Assert.DoesNotContain(aksi, a => a.Level == LevelRisiko.Aman);
        Assert.Equal(4, aksi.Select(a => a.JenisLokasi).Distinct().Count());
        Assert.All(aksi, a => Assert.False(string.IsNullOrWhiteSpace(a.Teks)));
    }

    [FaktaDb]
    public async Task Kota_referensi_berjumlah_12_dengan_koordinat_valid()
    {
        await using var db = DataDb.Buka();
        var kota = await db.Referensi.KotaReferensiAsync();

        Assert.Equal(12, kota.Count);
        Assert.Equal(12, kota.Select(k => k.Nama).Distinct().Count());
        Assert.All(kota, k => Assert.InRange(k.Koordinat.Lat, -11, 6)); // wilayah Indonesia
    }
}
