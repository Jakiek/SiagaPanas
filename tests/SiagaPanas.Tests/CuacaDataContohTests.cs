using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Kalkulasi;
using SiagaPanas.Core.Model;
using SiagaPanas.Core.Penilaian;

namespace SiagaPanas.Tests;

public class CuacaDataContohTests
{
    private static readonly DateOnly Mulai = new(2026, 12, 7);
    private static DataContohCuaca Buat() => new(Mulai, () => new DateTime(2026, 12, 7, 14, 30, 0));

    [Fact]
    public async Task Bentuk_TujuhHari168Jam_Deterministik()
    {
        var a = await Buat().PrakiraanPerJamAsync(DataUji.Yogyakarta);
        var b = await Buat().PrakiraanPerJamAsync(DataUji.Yogyakarta);
        Assert.Equal(SumberData.DataContoh, a.Sumber);
        Assert.Equal(7 * 24, a.PerJam.Count);
        Assert.Equal(a.PerJam, b.PerJam);
        Assert.Equal(new DateTime(2026, 12, 7), a.PerJam[0].Waktu);
        Assert.Equal(new DateTime(2026, 12, 13, 23, 0, 0), a.PerJam[^1].Waktu);
    }

    [Fact]
    public async Task Puncak_14Siang_Sekitar36Derajat_RH45()
    {
        var k = new Koordinat(0.03, 0); // selisih titik 0
        var h = await Buat().PrakiraanPerJamAsync(k);
        var p = h.PerJam.Single(x => x.Waktu == new DateTime(2026, 12, 7, 14, 0, 0));
        Assert.Equal(36.0, p.SuhuC, 1);
        Assert.Equal(45.0, p.Kelembapan, 1);
        Assert.Equal(27.0, h.PerJam[0].SuhuC, 1);
        Assert.Equal(82.0, h.PerJam[0].Kelembapan, 1);
    }

    [Fact]
    public async Task TujuhHariBerbeda()
    {
        var h = await Buat().PrakiraanPerJamAsync(new Koordinat(0.03, 0));
        var puncak = Enumerable.Range(0, 7).Select(d => h.PerJam.Single(x => x.Waktu == Mulai.ToDateTime(new TimeOnly(14, 0)).AddDays(d)).SuhuC).ToList();
        Assert.True(puncak.Distinct().Count() >= 3);
    }

    [Fact]
    public async Task Level_SiangBahayaPagiAmanAtauWaspada_DenganKalkulatorAsli()
    {
        var metode = new MetodeHeatIndex();
        var lokasi = DataUji.BuatLokasi();
        foreach (var k in new[] { DataUji.Yogyakarta, new Koordinat(0, 0), new Koordinat(0.06, 0), new Koordinat(-6.2, 106.8) })
        foreach (var hari in Enumerable.Range(0, 7))
        {
            var h = await Buat().PrakiraanPerJamAsync(k);
            var siang = h.PerJam.Single(x => x.Waktu == Mulai.ToDateTime(new TimeOnly(13, 0)).AddDays(hari));
            Assert.True(metode.Nilai(siang, lokasi, null).LevelDasar >= LevelRisiko.SangatWaspada, $"hari {hari} siang");
            var puncak = h.PerJam.Single(x => x.Waktu == Mulai.ToDateTime(new TimeOnly(14, 0)).AddDays(hari));
            Assert.True(metode.Nilai(puncak, lokasi, null).LevelDasar >= LevelRisiko.Bahaya, $"hari {hari} puncak");
            var pagi = h.PerJam.Single(x => x.Waktu == Mulai.ToDateTime(new TimeOnly(5, 0)).AddDays(hari));
            Assert.True(metode.Nilai(pagi, lokasi, null).LevelDasar <= LevelRisiko.Waspada, $"hari {hari} pagi");
        }
        Assert.True(KalkulatorHeatIndex.HitungC(36, 45) > 39.4);
    }

    [Fact]
    public async Task KondisiSaatIni_JamSekarang_DanBanyakKoordinatBerbedaSedikit()
    {
        var d = Buat();
        var k = await d.KondisiSaatIniAsync(DataUji.Yogyakarta);
        Assert.Equal(SumberData.DataContoh, k.Sumber);
        Assert.Equal(new DateTime(2026, 12, 7, 14, 0, 0), k.Pembacaan.Waktu);

        var banyak = await d.PrakiraanBanyakAsync([new Koordinat(-7.8, 110.4), new Koordinat(-6.2, 106.8)]);
        Assert.Equal(2, banyak.Count);
        Assert.NotEqual(banyak[0].PerJam.Max(p => p.SuhuC), banyak[1].PerJam.Max(p => p.SuhuC));
    }

    [Fact]
    public async Task SemuaPembacaan_Valid_UntukKoordinatEkstrem()
    {
        // PembacaanCuaca memvalidasi nilai; data contoh tidak boleh pernah membuat pembacaan tidak valid.
        foreach (var k in new[] { new Koordinat(-90, -180), new Koordinat(90, 180), new Koordinat(0, 0), new Koordinat(-7.8, 110.4) })
        {
            var hasil = await Buat().PrakiraanPerJamAsync(k, 16);
            Assert.Equal(16 * 24, hasil.PerJam.Count);
            Assert.All(hasil.PerJam, p =>
            {
                Assert.InRange(p.SuhuC, PembacaanCuaca.SuhuMinC, PembacaanCuaca.SuhuMaksC);
                Assert.InRange(p.Kelembapan, 0, 100);
                Assert.NotEqual(DateTimeKind.Utc, p.Waktu.Kind);
            });
            var kondisi = await Buat().KondisiSaatIniAsync(k);
            Assert.InRange(kondisi.Pembacaan.Kelembapan, 0, 100);
        }
    }
}
