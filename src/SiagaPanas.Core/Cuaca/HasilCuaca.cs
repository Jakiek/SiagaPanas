using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Cuaca;

/// <summary>Asal data cuaca: langsung dari penyedia, dari cache lokal (offline), atau data contoh demo.</summary>
public enum SumberData { Langsung, Cache, DataContoh }

/// <summary>Prakiraan per jam untuk satu titik. DiambilPada = kapan data diambil dari penyedia.</summary>
public record HasilPrakiraan(IReadOnlyList<PembacaanCuaca> PerJam, DateTimeOffset DiambilPada, SumberData Sumber)
{
    public bool DariCache => Sumber == SumberData.Cache;
}

/// <summary>Kondisi cuaca saat ini untuk satu titik.</summary>
public record KondisiSaatIni(PembacaanCuaca Pembacaan, DateTimeOffset DiambilPada, SumberData Sumber)
{
    public bool DariCache => Sumber == SumberData.Cache;
}

/// <summary>Galat saat mengambil cuaca; pesan sudah berbahasa Indonesia dan aman ditampilkan ke pengguna.</summary>
public class GalatCuacaException : Exception
{
    public GalatCuacaException(string pesan) : base(pesan) { }
    public GalatCuacaException(string pesan, Exception inner) : base(pesan, inner) { }
}

internal static class WaktuWib
{
    /// <summary>Waktu lokal Asia/Jakarta (UTC+7, tanpa DST) tanpa bergantung pada database zona waktu OS.</summary>
    public static DateTime Sekarang() => DateTime.SpecifyKind(DateTime.UtcNow.AddHours(7), DateTimeKind.Unspecified);
}
