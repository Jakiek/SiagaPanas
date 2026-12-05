using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Penilaian;

/// <summary>Aturan level efektif (docs/kontrak-domain.md): min(4, dasar + penyesuaian lokasi), hanya jika dasar ≥ Waspada.</summary>
public static class AturanLevel
{
    public static LevelRisiko Efektif(LevelRisiko dasar, Lokasi lokasi, Kegiatan? kegiatan)
    {
        ArgumentNullException.ThrowIfNull(lokasi);
        if (dasar < LevelRisiko.Waspada) return dasar;
        int naik = lokasi.PenyesuaianLevel(kegiatan);
        return (LevelRisiko)Math.Min((int)LevelRisiko.BahayaEkstrem, (int)dasar + naik);
    }
}
