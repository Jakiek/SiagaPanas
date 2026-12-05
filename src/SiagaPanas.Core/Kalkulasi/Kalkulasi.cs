using SiagaPanas.Core.Model;
namespace SiagaPanas.Core.Kalkulasi;

/// <summary>Heat index NOAA/NWS (rumus sederhana + regresi Rothfusz + penyesuaian).</summary>
public static class KalkulatorHeatIndex
{
    public static double HitungC(double suhuC, double rh)
    {
        double t = suhuC * 9 / 5 + 32;
        double hi = 0.5 * (t + 61 + (t - 68) * 1.2 + rh * 0.094);
        if ((hi + t) / 2 >= 80)
        {
            hi = -42.379 + 2.04901523 * t + 10.14333127 * rh - 0.22475541 * t * rh
               - 0.00683783 * t * t - 0.05481717 * rh * rh + 0.00122874 * t * t * rh
               + 0.00085282 * t * rh * rh - 0.00000199 * t * t * rh * rh;
            if (rh < 13 && t is >= 80 and <= 112)
                hi -= (13 - rh) / 4 * Math.Sqrt((17 - Math.Abs(t - 95)) / 17);
            else if (rh > 85 && t is >= 80 and <= 87)
                hi += (rh - 85) / 10 * ((87 - t) / 5);
        }
        return (hi - 32) * 5 / 9;
    }
}

public static class PenilaiRisiko
{
    public static LevelRisiko LevelDasar(double hiC) => hiC switch
    {
        < 26.7 => LevelRisiko.Aman,
        < 32.2 => LevelRisiko.Waspada,
        < 39.4 => LevelRisiko.SangatWaspada,
        < 51.7 => LevelRisiko.Bahaya,
        _ => LevelRisiko.BahayaEkstrem
    };

    public static PenilaianRisiko Nilai(PembacaanCuaca p, Lokasi lokasi, bool kegiatanBerat = false)
    {
        double hi = KalkulatorHeatIndex.HitungC(p.SuhuC, p.Kelembapan);
        var dasar = LevelDasar(hi);
        int naik = dasar >= LevelRisiko.Waspada ? lokasi.PenyesuaianLevel(kegiatanBerat) : 0;
        return new(p.Waktu, hi, dasar, (LevelRisiko)Math.Min(4, (int)dasar + naik));
    }

    /// <summary>Jam mulai pertama dengan semua jam selama durasi berlevel ≤ Waspada; null jika tidak ada.</summary>
    public static DateTime? JamAmanTerdekat(IReadOnlyList<PenilaianRisiko> perJam, DateTime mulaiDari, int durasiJam)
    {
        var urut = perJam.Where(x => x.Waktu >= mulaiDari).OrderBy(x => x.Waktu).ToList();
        for (int i = 0; i + durasiJam <= urut.Count; i++)
            if (urut.Skip(i).Take(durasiJam).All(x => x.LevelEfektif <= LevelRisiko.Waspada))
                return urut[i].Waktu;
        return null;
    }
}
