using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Penilaian;

/// <summary>Memilih strategi: WBGT untuk kegiatan olahraga, selain itu heat index.</summary>
public sealed class PemilihMetode(IMetodePenilaian heatIndex, IMetodePenilaian wbgt)
{
    private readonly IMetodePenilaian _heatIndex = heatIndex ?? throw new ArgumentNullException(nameof(heatIndex));
    private readonly IMetodePenilaian _wbgt = wbgt ?? throw new ArgumentNullException(nameof(wbgt));

    public IMetodePenilaian Untuk(Kegiatan? kegiatan) => kegiatan is { AdalahOlahraga: true } ? _wbgt : _heatIndex;
}
