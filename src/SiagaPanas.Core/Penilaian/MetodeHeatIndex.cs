using SiagaPanas.Core.Kalkulasi;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Penilaian;

/// <summary>Penilaian umum: heat index NOAA dengan kategori level NOAA (°C).</summary>
public sealed class MetodeHeatIndex : IMetodePenilaian
{
    public JenisMetode Jenis => JenisMetode.HeatIndex;

    /// <summary>Kategori NOAA (°C), batas bawah inklusif: 26,7 / 32,2 / 39,4 / 51,7.</summary>
    public static LevelRisiko LevelDasar(double hiC) => hiC switch
    {
        < 26.7 => LevelRisiko.Aman,
        < 32.2 => LevelRisiko.Waspada,
        < 39.4 => LevelRisiko.SangatWaspada,
        < 51.7 => LevelRisiko.Bahaya,
        _ => LevelRisiko.BahayaEkstrem,
    };

    public PenilaianRisiko Nilai(PembacaanCuaca pembacaan, Lokasi lokasi, Kegiatan? kegiatan)
    {
        ArgumentNullException.ThrowIfNull(pembacaan);
        double hi = KalkulatorHeatIndex.HitungC(pembacaan.SuhuC, pembacaan.Kelembapan);
        var dasar = LevelDasar(hi);
        return new PenilaianRisiko(pembacaan.Waktu, Jenis, hi, dasar, AturanLevel.Efektif(dasar, lokasi, kegiatan));
    }
}
