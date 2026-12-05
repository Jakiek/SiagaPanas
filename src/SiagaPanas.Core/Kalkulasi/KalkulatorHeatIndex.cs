namespace SiagaPanas.Core.Kalkulasi;

/// <summary>Heat index NOAA/NWS: rumus sederhana, regresi Rothfusz bila rata-rata ≥ 80°F, plus dua penyesuaian.</summary>
public static class KalkulatorHeatIndex
{
    /// <summary>Heat index dalam °F untuk suhu tF (°F) dan kelembapan rh (0–100 %).</summary>
    public static double HitungF(double tF, double rh)
    {
        CekKelembapan(rh);
        if (!double.IsFinite(tF)) throw new ArgumentOutOfRangeException(nameof(tF), tF, "Suhu harus angka hingga (bukan NaN/Infinity).");

        // 1. Rumus sederhana (Steadman).
        double sederhana = 0.5 * (tF + 61.0 + (tF - 68.0) * 1.2 + rh * 0.094);

        // 2. Regresi Rothfusz hanya jika rata-rata sederhana dan suhu ≥ 80°F.
        if ((sederhana + tF) / 2.0 < 80.0) return sederhana;

        double hi = -42.379
                    + 2.04901523 * tF
                    + 10.14333127 * rh
                    - 0.22475541 * tF * rh
                    - 0.00683783 * tF * tF
                    - 0.05481717 * rh * rh
                    + 0.00122874 * tF * tF * rh
                    + 0.00085282 * tF * rh * rh
                    - 0.00000199 * tF * tF * rh * rh;

        // Penyesuaian 1: kelembapan sangat rendah.
        if (rh < 13.0 && tF is >= 80.0 and <= 112.0)
            hi -= (13.0 - rh) / 4.0 * Math.Sqrt((17.0 - Math.Abs(tF - 95.0)) / 17.0);
        // Penyesuaian 2: kelembapan sangat tinggi pada suhu 80–87°F.
        else if (rh > 85.0 && tF is >= 80.0 and <= 87.0)
            hi += (rh - 85.0) / 10.0 * ((87.0 - tF) / 5.0);

        return hi;
    }

    /// <summary>Heat index dalam °C untuk suhu tC (°C) dan kelembapan rh (0–100 %).</summary>
    public static double HitungC(double tC, double rh)
    {
        CekSuhuC(tC, nameof(tC));
        return (HitungF(tC * 9.0 / 5.0 + 32.0, rh) - 32.0) * 5.0 / 9.0;
    }

    internal static void CekSuhuC(double tC, string nama)
    {
        if (!double.IsFinite(tC)) throw new ArgumentOutOfRangeException(nama, tC, "Suhu harus angka hingga (bukan NaN/Infinity).");
    }

    internal static void CekKelembapan(double rh)
    {
        if (!double.IsFinite(rh) || rh is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(rh), "Kelembapan harus 0–100 %.");
    }
}
