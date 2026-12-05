using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Tests;

public class LayananJelajahTests
{
    private static readonly Koordinat A = new(-6.2, 106.8), B = new(-7.8, 110.4), C = new(-5.1, 119.4);
    private static KotaReferensi Kota(int id, string nama, Koordinat k) => new(id, nama, "Prov", k);

    private static IReadOnlyList<PembacaanCuaca> Data(Koordinat k)
    {
        // A: puncak 36/45 pada hari ke-2; B: puncak 33/60 pada hari ke-1; C: selalu sejuk 24/60.
        var l = new List<PembacaanCuaca>();
        for (int d = 0; d < 3; d++)
            for (int j = 0; j < 24; j++)
            {
                double t = 24, rh = 60;
                if (j == 14)
                {
                    if (k == A && d == 2) { t = 36; rh = 45; }
                    else if (k == A) { t = 30; rh = 60; }
                    else if (k == B && d == 1) { t = 33; rh = 60; }
                    else if (k == B) { t = 28; rh = 60; }
                }
                l.Add(DataUji.Cuaca(DataUji.Jam(j, d), t, rh));
            }
        return l;
    }

    [Fact]
    public async Task Peringkat_UrutMaksTurunDenganHariTerpanasDanLevel()
    {
        var cuaca = new CuacaPalsu(Data);
        var hasil = await new LayananJelajah(cuaca).PeringkatAsync([Kota(1, "Sejuk", C), Kota(2, "Jakarta", A), Kota(3, "Yogya", B)]);

        Assert.Equal(1, cuaca.Panggilan); // satu permintaan multi-koordinat
        Assert.Equal(7, cuaca.Hari);
        Assert.Equal(["Jakarta", "Yogya", "Sejuk"], hasil.Select(h => h.Kota.Nama));
        Assert.Equal([1, 2, 3], hasil.Select(h => h.Peringkat));
        Assert.True(hasil[0].HeatIndexMaksC > hasil[1].HeatIndexMaksC && hasil[1].HeatIndexMaksC > hasil[2].HeatIndexMaksC);
        Assert.Equal(DateOnly.FromDateTime(DataUji.Hari0.AddDays(2)), hasil[0].HariTerpanas);
        Assert.Equal(DateOnly.FromDateTime(DataUji.Hari0.AddDays(1)), hasil[1].HariTerpanas);
        Assert.True(hasil[0].LevelMaks >= LevelRisiko.Bahaya);
        Assert.Equal(LevelRisiko.Aman, hasil[2].LevelMaks);
        Assert.Equal(3, hasil[0].HarianMaks.Count);
        Assert.Equal(hasil[0].HeatIndexMaksC, hasil[0].HarianMaks.Max(h => h.HiMaksC));
    }

    [Fact]
    public async Task Peringkat_Kosong_TanpaPermintaan()
    {
        var cuaca = new CuacaPalsu();
        Assert.Empty(await new LayananJelajah(cuaca).PeringkatAsync([]));
        Assert.Equal(0, cuaca.Panggilan);
    }
}
