using SiagaPanas.Core.Kalkulasi;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Penilaian;

/// <summary>Penilaian olahraga: sWBGT dengan ambang per profil peserta (profil kosong = BelumTerlatih).</summary>
public sealed class MetodeWbgt : IMetodePenilaian
{
    private const double Toleransi = 1e-9;
    private readonly Dictionary<ProfilPeserta, AmbangWbgt[]> _perProfil;

    public JenisMetode Jenis => JenisMetode.Wbgt;

    /// <summary>
    /// Tabel harus memuat kedua profil, dan tiap profil menutup 0..∞ tanpa celah atau tumpang tindih:
    /// baris pertama MinC ≤ 0, tiap MinC = MaxC baris sebelumnya, baris terakhir MaxC null. Jika tidak, ArgumentException.
    /// </summary>
    public MetodeWbgt(IReadOnlyList<AmbangWbgt> ambang)
    {
        ArgumentNullException.ThrowIfNull(ambang);
        _perProfil = [];
        foreach (var profil in Enum.GetValues<ProfilPeserta>())
        {
            var baris = ambang.Where(a => a.Profil == profil).OrderBy(a => a.MinC).ToArray();
            CekTertutup(profil, baris);
            _perProfil[profil] = baris;
        }
    }

    private static void CekTertutup(ProfilPeserta profil, AmbangWbgt[] baris)
    {
        if (baris.Length == 0)
            throw new ArgumentException($"Ambang WBGT untuk profil {profil} kosong.");
        if (baris[0].MinC > Toleransi)
            throw new ArgumentException($"Ambang WBGT profil {profil} harus mulai dari 0 atau lebih rendah (MinC pertama {baris[0].MinC}).");
        for (int i = 0; i < baris.Length; i++)
        {
            bool terakhir = i == baris.Length - 1;
            if (terakhir)
            {
                if (baris[i].MaxC is not null)
                    throw new ArgumentException($"Ambang WBGT profil {profil}: baris terakhir harus tanpa batas atas.");
                continue;
            }
            double? maks = baris[i].MaxC;
            if (maks is null)
                throw new ArgumentException($"Ambang WBGT profil {profil}: ada baris tanpa batas atas sebelum baris lain.");
            if (maks <= baris[i].MinC)
                throw new ArgumentException($"Ambang WBGT profil {profil}: MaxC harus lebih besar dari MinC ({baris[i].MinC}).");
            if (Math.Abs(maks.Value - baris[i + 1].MinC) > Toleransi)
                throw new ArgumentException($"Ambang WBGT profil {profil}: celah atau tumpang tindih antara {maks} dan {baris[i + 1].MinC}.");
        }
    }

    /// <summary>Baris ambang yang berlaku untuk nilai WBGT. Nilai di bawah baris pertama memakai baris pertama.</summary>
    public AmbangWbgt CariAmbang(ProfilPeserta profil, double wbgtC)
    {
        var baris = _perProfil[profil];
        for (int i = baris.Length - 1; i >= 0; i--)
            if (wbgtC >= baris[i].MinC) return baris[i];
        return baris[0];
    }

    public PenilaianRisiko Nilai(PembacaanCuaca pembacaan, Lokasi lokasi, Kegiatan? kegiatan)
    {
        ArgumentNullException.ThrowIfNull(pembacaan);
        double wbgt = KalkulatorWbgt.HitungC(pembacaan.SuhuC, pembacaan.Kelembapan);
        var profil = kegiatan?.ProfilPeserta ?? ProfilPeserta.BelumTerlatih;
        var baris = CariAmbang(profil, wbgt);
        return new PenilaianRisiko(pembacaan.Waktu, Jenis, wbgt, baris.Level,
            AturanLevel.Efektif(baris.Level, lokasi, kegiatan), baris.AksiSingkat);
    }
}
