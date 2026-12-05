using System.Globalization;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Api;

/// <summary>Membaca dan memvalidasi query string; semua galat dikumpulkan dalam bahasa Indonesia.</summary>
public sealed class Masukan(IQueryCollection q)
{
    private static readonly string[] FormatWaktu = ["yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss"];

    public List<string> Galat { get; } = [];
    public bool Valid => Galat.Count == 0;
    public string Pesan => string.Join(" ", Galat);

    public double Angka(string nama, double min, double maks)
    {
        string? s = q[nama].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(s)) { Galat.Add($"Parameter '{nama}' wajib diisi."); return 0; }
        if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) || !double.IsFinite(v))
        { Galat.Add($"Parameter '{nama}' harus berupa angka."); return 0; }
        if (v < min || v > maks) { Galat.Add($"Parameter '{nama}' harus antara {min:0.##} dan {maks:0.##}."); return 0; }
        return v;
    }

    public int Bulat(string nama, int min, int maks, int bawaan)
    {
        string? s = q[nama].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(s)) return bawaan;
        if (!int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v))
        { Galat.Add($"Parameter '{nama}' harus berupa bilangan bulat."); return bawaan; }
        if (v < min || v > maks) { Galat.Add($"Parameter '{nama}' harus antara {min} dan {maks}."); return bawaan; }
        return v;
    }

    public bool Boolean(string nama)
    {
        string? s = q[nama].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(s)) return false;
        if (bool.TryParse(s, out var v)) return v;
        Galat.Add($"Parameter '{nama}' harus 'true' atau 'false'.");
        return false;
    }

    public ProfilPeserta? Profil()
    {
        string? s = q["profil"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(s)) return null;
        try { return KodeDb.DariDb<ProfilPeserta>(s); }
        catch (ArgumentException)
        {
            Galat.Add("Parameter 'profil' harus 'terlatih' atau 'belum_terlatih'.");
            return null;
        }
    }

    /// <summary>Waktu WIB format yyyy-MM-ddTHH:mm; tidak boleh lebih dari 1 jam di masa lalu. Kosong = sekarang.</summary>
    public DateTime Mulai(DateTime sekarang)
    {
        string? s = q["mulai"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(s)) return sekarang;
        if (!DateTime.TryParseExact(s, FormatWaktu, CultureInfo.InvariantCulture, DateTimeStyles.None, out var v))
        { Galat.Add("Parameter 'mulai' harus berformat yyyy-MM-ddTHH:mm (waktu WIB), contoh 2026-12-08T06:00."); return sekarang; }
        if (v < sekarang.AddHours(-1))
        { Galat.Add("Parameter 'mulai' tidak boleh lebih dari 1 jam di masa lalu."); return sekarang; }
        return DateTime.SpecifyKind(v, DateTimeKind.Unspecified);
    }
}
