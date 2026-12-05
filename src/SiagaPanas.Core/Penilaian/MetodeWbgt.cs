using SiagaPanas.Core.Kalkulasi;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Penilaian;

/// <summary>Penilaian olahraga: sWBGT dengan ambang per profil peserta (profil kosong = BelumTerlatih).</summary>
public sealed class MetodeWbgt : IMetodePenilaian
{
    private const int JumlahLevel = 5;
    private readonly Dictionary<ProfilPeserta, AmbangWbgt[]> _perProfil;

    public JenisMetode Jenis => JenisMetode.Wbgt;

    /// <summary>
    /// Tabel harus memuat kedua profil; tiap profil punya level 0..4 masing-masing sekali dan menutup 0..∞ dengan batas
    /// tercetak resolusi 0,1 °C (kontrak domain): MinC pertama = 0, MinC berikutnya = MaxC sebelumnya + 0,1
    /// (dibulatkan 1 desimal), MaxC terakhir null, MaxC ≥ MinC, tanpa NaN/Infinity. Jika tidak, ArgumentException.
    /// </summary>
    public MetodeWbgt(IReadOnlyList<AmbangWbgt> ambang)
    {
        ArgumentNullException.ThrowIfNull(ambang);
        _perProfil = [];
        foreach (var profil in Enum.GetValues<ProfilPeserta>())
        {
            var baris = ambang.Where(a => a.Profil == profil).OrderBy(a => a.Level).ToArray();
            CekTabel(profil, baris);
            _perProfil[profil] = baris;
        }
    }

    private static void CekTabel(ProfilPeserta profil, AmbangWbgt[] baris)
    {
        if (baris.Length == 0)
            throw new ArgumentException($"Ambang WBGT untuk profil {profil} kosong.");
        if (baris.Length != JumlahLevel || baris.Select(b => (int)b.Level).Distinct().Count() != JumlahLevel
            || baris.Where((b, i) => (int)b.Level != i).Any())
            throw new ArgumentException($"Ambang WBGT profil {profil} harus memuat level 0..4 masing-masing tepat sekali.");

        for (int i = 0; i < baris.Length; i++)
        {
            var b = baris[i];
            if (!double.IsFinite(b.MinC) || (b.MaxC is { } m0 && !double.IsFinite(m0)))
                throw new ArgumentException($"Ambang WBGT profil {profil} level {(int)b.Level}: batas harus angka hingga.");
            if (i == 0 && b.MinC != 0.0)
                throw new ArgumentException($"Ambang WBGT profil {profil}: MinC pita pertama harus 0 (ternyata {b.MinC}).");
            if (i == baris.Length - 1)
            {
                if (b.MaxC is not null)
                    throw new ArgumentException($"Ambang WBGT profil {profil}: pita terakhir harus tanpa batas atas.");
                continue;
            }
            if (b.MaxC is not { } maks)
                throw new ArgumentException($"Ambang WBGT profil {profil}: pita level {(int)b.Level} tanpa batas atas sebelum pita lain.");
            if (maks < b.MinC)
                throw new ArgumentException($"Ambang WBGT profil {profil}: MaxC {maks} lebih kecil dari MinC {b.MinC}.");
            double harapan = Bulatkan(maks + 0.1);
            if (baris[i + 1].MinC != harapan)
                throw new ArgumentException(
                    $"Ambang WBGT profil {profil}: pita berikutnya harus mulai di {harapan} (MaxC {maks} + 0,1), ternyata {baris[i + 1].MinC}.");
        }
    }

    private static double Bulatkan(double nilai) => Math.Round(nilai, 1, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Baris ambang untuk nilai WBGT: dibulatkan ke 1 desimal (MidpointRounding.AwayFromZero), lalu dicari pita dengan
    /// MinC ≤ v ≤ MaxC (MaxC null = terbuka). Nilai di bawah 0 memakai pita pertama. NaN/Infinity ditolak.
    /// </summary>
    public AmbangWbgt CariAmbang(ProfilPeserta profil, double wbgtC)
    {
        if (!double.IsFinite(wbgtC)) throw new ArgumentOutOfRangeException(nameof(wbgtC), wbgtC, "WBGT harus angka hingga.");
        double v = Bulatkan(wbgtC);
        var baris = _perProfil[profil];
        foreach (var b in baris)
            if (v >= b.MinC && (b.MaxC is null || v <= b.MaxC)) return b;
        return baris[0]; // di bawah 0 (tabel dibuat bersambung, jadi hanya mungkin untuk v < 0)
    }

    public PenilaianRisiko Nilai(PembacaanCuaca pembacaan, Lokasi lokasi, Kegiatan? kegiatan)
    {
        ArgumentNullException.ThrowIfNull(pembacaan);
        double wbgt = KalkulatorWbgt.HitungC(pembacaan.SuhuC, pembacaan.Kelembapan, pembacaan.RadiasiLangsung);
        var profil = kegiatan?.ProfilPeserta ?? ProfilPeserta.BelumTerlatih;
        var baris = CariAmbang(profil, wbgt);
        return new PenilaianRisiko(pembacaan.Waktu, Jenis, wbgt, baris.Level,
            AturanLevel.Efektif(baris.Level, lokasi, kegiatan), baris.AksiSingkat);
    }
}
