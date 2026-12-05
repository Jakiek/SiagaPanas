namespace SiagaPanas.Core;

/// <summary>
/// Waktu lokal Asia/Jakarta (WIB, UTC+7 tanpa DST). Seluruh aplikasi memakai ini, bukan <c>DateTime.Now</c>,
/// agar hasil tidak bergantung pada zona waktu mesin (docs/kontrak-domain.md, bagian Konfigurasi).
/// Nilai <see cref="DateTime"/> di domain adalah waktu dinding WIB dengan Kind Unspecified; Kind Utc ditolak.
/// </summary>
public static class WaktuWib
{
    /// <summary>Waktu WIB sekarang (UTC+7), Kind Unspecified; tanpa bergantung pada database zona waktu OS.</summary>
    public static DateTime Sekarang() => DateTime.SpecifyKind(DateTime.UtcNow.AddHours(7), DateTimeKind.Unspecified);

    /// <summary>Melempar ArgumentException jika <paramref name="waktu"/> ber-Kind Utc (harus waktu WIB lokal).</summary>
    internal static DateTime PastikanLokal(DateTime waktu, string namaParameter) =>
        waktu.Kind == DateTimeKind.Utc
            ? throw new ArgumentException("Waktu harus WIB lokal, bukan UTC.", namaParameter)
            : waktu;
}
