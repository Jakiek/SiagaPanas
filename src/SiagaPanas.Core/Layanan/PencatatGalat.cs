using System.Globalization;

namespace SiagaPanas.Core.Layanan;

/// <summary>Menambahkan baris berstempel waktu ke <c>data/galat.log</c> di samping program. Aman lintas-thread, tidak pernah melempar.</summary>
public static class PencatatGalat
{
    private static readonly object Kunci = new();

    /// <summary>Jalur berkas log; bisa diganti (mis. oleh test).</summary>
    public static string JalurBerkas { get; set; } = Path.Combine(AppContext.BaseDirectory, "data", "galat.log");

    public static void Catat(Exception ex) => Tulis(ex.ToString());
    public static void Catat(string pesan) => Tulis(pesan);
    public static void Catat(string konteks, Exception ex) => Tulis($"{konteks}: {ex}");

    private static void Tulis(string isi)
    {
        try
        {
            string baris = $"{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)} {isi.ReplaceLineEndings(" | ")}{Environment.NewLine}";
            lock (Kunci)
            {
                string? folder = Path.GetDirectoryName(JalurBerkas);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                File.AppendAllText(JalurBerkas, baris);
            }
        }
        catch
        {
            // Pencatat tidak boleh menjadi sumber galat baru.
        }
    }
}
