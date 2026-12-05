using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Kalkulasi;
using SiagaPanas.Core.Model;
using SiagaPanas.Core.Penilaian;

namespace SiagaPanas.Core.Layanan;

/// <summary>Heat index maksimum satu hari.</summary>
public record HiHarian(DateOnly Tanggal, double HiMaksC);

public record PeringkatKota(int Peringkat, KotaReferensi Kota, double HeatIndexMaksC, LevelRisiko LevelMaks,
    DateOnly HariTerpanas, IReadOnlyList<HiHarian> HarianMaks);

/// <summary>Peringkat kota terpanas 7 hari ke depan dengan satu permintaan multi-koordinat.</summary>
public sealed class LayananJelajah(IPenyediaCuaca cuaca)
{
    private readonly IPenyediaCuaca _cuaca = cuaca ?? throw new ArgumentNullException(nameof(cuaca));

    /// <summary>Urut heat index maksimum menurun (seri: nama kota). Kota tanpa data dilewati.</summary>
    public async Task<IReadOnlyList<PeringkatKota>> PeringkatAsync(IReadOnlyList<KotaReferensi> kota, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(kota);
        if (kota.Count == 0) return [];
        var hasil = await _cuaca.PrakiraanBanyakAsync(kota.Select(k => k.Koordinat).ToList(), 7, ct);
        if (hasil.Count != kota.Count) throw new GalatCuacaException("Jumlah hasil cuaca tidak sesuai jumlah kota.");

        var tanpaNomor = new List<(KotaReferensi Kota, double Maks, DateOnly Hari, List<HiHarian> Harian)>();
        for (int i = 0; i < kota.Count; i++)
        {
            var harian = hasil[i].PerJam
                .GroupBy(p => DateOnly.FromDateTime(p.Waktu))
                .Select(g => new HiHarian(g.Key, g.Max(p => KalkulatorHeatIndex.HitungC(p.SuhuC, p.Kelembapan))))
                .OrderBy(h => h.Tanggal).ToList();
            if (harian.Count == 0) continue;
            var puncak = harian.MaxBy(h => h.HiMaksC)!; // seri: hari paling awal
            tanpaNomor.Add((kota[i], puncak.HiMaksC, puncak.Tanggal, harian));
        }

        return tanpaNomor
            .OrderByDescending(x => x.Maks).ThenBy(x => x.Kota.Nama, StringComparer.CurrentCultureIgnoreCase)
            .Select((x, n) => new PeringkatKota(n + 1, x.Kota, x.Maks, MetodeHeatIndex.LevelDasar(x.Maks), x.Hari, x.Harian))
            .ToList();
    }
}
