using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Penilaian;

/// <summary>Strategi penilaian risiko satu jam cuaca: heat index (umum) atau WBGT (olahraga).</summary>
public interface IMetodePenilaian
{
    JenisMetode Jenis { get; }
    PenilaianRisiko Nilai(PembacaanCuaca pembacaan, Lokasi lokasi, Kegiatan? kegiatan);
}
