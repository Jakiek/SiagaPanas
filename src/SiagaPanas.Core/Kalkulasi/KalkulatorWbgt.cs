namespace SiagaPanas.Core.Kalkulasi;

/// <summary>
/// Perkiraan WBGT dari suhu, kelembapan, dan (opsional) radiasi langsung.
/// <list type="bullet">
/// <item>Jam bermatahari (DNI ≥ 120 W/m², batas "sunshine" WMO) atau radiasi tidak diketahui: sWBGT Biro Meteorologi Australia
/// (docs/riset/swbgt-bom.md). Rumus ini mengasumsikan radiasi cukup tinggi dan angin lemah.</item>
/// <item>Jam tanpa sinar matahari langsung: WBGT teduh 0,7·Tw + 0,3·T (WBGT tanpa beban surya ISO 7243/NIOSH dengan suhu bola ≈ suhu udara),
/// Tw = suhu bola basah Stull (2011) (docs/riset/wbgt-teduh.md).</item>
/// </list>
/// </summary>
public static class KalkulatorWbgt
{
    /// <summary>Batas radiasi langsung (W/m²) untuk "ada sinar matahari" menurut definisi sunshine duration WMO.</summary>
    public const double AmbangSinarMatahariWm2 = 120.0;

    /// <summary>Tekanan uap air e (hPa) = RH/100 × 6,105 × exp(17,27·T / (237,7 + T)).</summary>
    public static double TekananUapHpa(double tC, double rh)
    {
        KalkulatorHeatIndex.CekSuhuC(tC, nameof(tC));
        KalkulatorHeatIndex.CekKelembapan(rh);
        return rh / 100.0 * 6.105 * Math.Exp(17.27 * tC / (237.7 + tC));
    }

    /// <summary>sWBGT (°C) ≈ 0,567·T + 0,393·e + 3,94 (BoM). Suhu NaN/Infinity atau RH di luar 0–100 melempar ArgumentOutOfRangeException.</summary>
    public static double HitungC(double tC, double rh) => 0.567 * tC + 0.393 * TekananUapHpa(tC, rh) + 3.94;

    /// <summary>
    /// Suhu bola basah (°C) menurut Stull (2011):
    /// Tw = T·atan(0,151977·(RH+8,313659)^0,5) + atan(T+RH) − atan(RH−1,676331) + 0,00391838·RH^1,5·atan(0,023101·RH) − 4,686035.
    /// Berlaku RH 5–99 % dan T −20…50 °C (galat rata-rata &lt; 0,3 °C); di luar rentang itu RH dijepit ke 5–99.
    /// </summary>
    public static double SuhuBolaBasahC(double tC, double rh)
    {
        KalkulatorHeatIndex.CekSuhuC(tC, nameof(tC));
        KalkulatorHeatIndex.CekKelembapan(rh);
        double r = Math.Clamp(rh, 5.0, 99.0);
        return tC * Math.Atan(0.151977 * Math.Sqrt(r + 8.313659))
               + Math.Atan(tC + r)
               - Math.Atan(r - 1.676331)
               + 0.00391838 * Math.Pow(r, 1.5) * Math.Atan(0.023101 * r)
               - 4.686035;
    }

    /// <summary>WBGT teduh (°C) = 0,7·Tw + 0,3·T, untuk jam tanpa sinar matahari langsung.</summary>
    public static double HitungTeduhC(double tC, double rh) => 0.7 * SuhuBolaBasahC(tC, rh) + 0.3 * tC;

    /// <summary>True jika jam itu dianggap bermatahari: radiasi tidak diketahui (konservatif) atau DNI ≥ 120 W/m².</summary>
    public static bool AdaSinarMatahari(double? radiasiLangsungWm2) =>
        radiasiLangsungWm2 is not double r || r >= AmbangSinarMatahariWm2;

    /// <summary>Perkiraan WBGT: sWBGT bila bermatahari, WBGT teduh bila tidak.</summary>
    public static double HitungC(double tC, double rh, double? radiasiLangsungWm2) =>
        AdaSinarMatahari(radiasiLangsungWm2) ? HitungC(tC, rh) : HitungTeduhC(tC, rh);
}
