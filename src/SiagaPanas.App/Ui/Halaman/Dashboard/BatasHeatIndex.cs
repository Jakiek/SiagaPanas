using SiagaPanas.Core.Model;
using SiagaPanas.Core.Penilaian;

namespace SiagaPanas.App.Ui.Halaman.Dashboard;

/// <summary>
/// Batas bawah kategori NOAA (°C) untuk menggambar pita level dan tabel di halaman Tentang.
/// Nilainya harus sama dengan <see cref="MetodeHeatIndex.LevelDasar"/> (docs/kontrak-domain.md); logika penilaian tetap di Core.
/// </summary>
internal static class BatasHeatIndex
{
    /// <summary>Batas bawah level 1..4 (Waspada, Sangat Waspada, Bahaya, Bahaya Ekstrem).</summary>
    public static readonly double[] BatasBawahLevel1Sampai4 = [26.7, 32.2, 39.4, 51.7];

    static BatasHeatIndex()
    {
        // Penjaga kecil: jika Core berubah dan angka di sini lupa diubah, terlihat saat Debug.
        for (int i = 0; i < BatasBawahLevel1Sampai4.Length; i++)
        {
            double b = BatasBawahLevel1Sampai4[i];
            System.Diagnostics.Debug.Assert(MetodeHeatIndex.LevelDasar(b) == (LevelRisiko)(i + 1), "Batas heat index tidak sinkron dengan Core.");
            System.Diagnostics.Debug.Assert(MetodeHeatIndex.LevelDasar(b - 0.01) == (LevelRisiko)i, "Batas heat index tidak sinkron dengan Core.");
        }
    }

    /// <summary>Batas bawah level (null untuk Aman) dan batas atas eksklusif (null untuk Bahaya Ekstrem).</summary>
    public static (double? Bawah, double? Atas) Rentang(LevelRisiko level)
    {
        int i = (int)level;
        double? bawah = i == 0 ? null : BatasBawahLevel1Sampai4[i - 1];
        double? atas = i >= BatasBawahLevel1Sampai4.Length ? null : BatasBawahLevel1Sampai4[i];
        return (bawah, atas);
    }
}
