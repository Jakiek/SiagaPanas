using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Penilaian;

/// <summary>Menilai risiko jam-per-jam dengan metode yang dipilih sesuai kegiatan.</summary>
public sealed class PenilaiRisiko(PemilihMetode pemilih)
{
    private readonly PemilihMetode _pemilih = pemilih ?? throw new ArgumentNullException(nameof(pemilih));

    /// <summary>Penilai dengan tabel WBGT bawaan (tanpa database).</summary>
    public static PenilaiRisiko Bawaan() => Dengan(AmbangWbgtBawaan.Tabel);

    /// <summary>Penilai dengan tabel WBGT dari database.</summary>
    public static PenilaiRisiko Dengan(IReadOnlyList<AmbangWbgt> ambang) =>
        new(new PemilihMetode(new MetodeHeatIndex(), new MetodeWbgt(ambang)));

    public IMetodePenilaian MetodeUntuk(Kegiatan? kegiatan) => _pemilih.Untuk(kegiatan);

    public PenilaianRisiko Nilai(PembacaanCuaca pembacaan, Lokasi lokasi, Kegiatan? kegiatan = null) =>
        _pemilih.Untuk(kegiatan).Nilai(pembacaan, lokasi, kegiatan);

    public IReadOnlyList<PenilaianRisiko> NilaiSemua(IEnumerable<PembacaanCuaca> pembacaan, Lokasi lokasi, Kegiatan? kegiatan = null)
    {
        ArgumentNullException.ThrowIfNull(pembacaan);
        var metode = _pemilih.Untuk(kegiatan);
        return pembacaan.Select(p => metode.Nilai(p, lokasi, kegiatan)).ToList();
    }
}
