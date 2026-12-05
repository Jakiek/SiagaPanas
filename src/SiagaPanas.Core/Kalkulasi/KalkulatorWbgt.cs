namespace SiagaPanas.Core.Kalkulasi;

/// <summary>Pendekatan sWBGT (Biro Meteorologi Australia) dari suhu dan tekanan uap air.</summary>
public static class KalkulatorWbgt
{
    /// <summary>Tekanan uap air e (hPa) = RH/100 × 6,105 × exp(17,27·T / (237,7 + T)).</summary>
    public static double TekananUapHpa(double tC, double rh)
    {
        KalkulatorHeatIndex.CekSuhuC(tC, nameof(tC));
        KalkulatorHeatIndex.CekKelembapan(rh);
        return rh / 100.0 * 6.105 * Math.Exp(17.27 * tC / (237.7 + tC));
    }

    /// <summary>WBGT (°C) ≈ 0,567·T + 0,393·e + 3,94 (sumber: docs/riset/swbgt-bom.md). Suhu NaN/Infinity atau RH di luar 0–100 melempar ArgumentOutOfRangeException.</summary>
    public static double HitungC(double tC, double rh) => 0.567 * tC + 0.393 * TekananUapHpa(tC, rh) + 3.94;
}
