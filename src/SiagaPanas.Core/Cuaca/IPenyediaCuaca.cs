using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Cuaca;

public interface IPenyediaCuaca
{
    Task<HasilPrakiraan> PrakiraanPerJamAsync(Koordinat k, int hari = 7, CancellationToken ct = default);
    Task<KondisiSaatIni> KondisiSaatIniAsync(Koordinat k, CancellationToken ct = default);

    /// <summary>Prakiraan beberapa titik sekaligus; hasil berurutan sama dengan daftar masukan.</summary>
    Task<IReadOnlyList<HasilPrakiraan>> PrakiraanBanyakAsync(IReadOnlyList<Koordinat> daftar, int hari = 7, CancellationToken ct = default);
}
