using System.Globalization;
using System.Text.Json;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Cuaca;

/// <summary>Hasil parsing satu lokasi dari respons Open-Meteo.</summary>
internal sealed record LokasiTerurai(IReadOnlyList<PembacaanCuaca> PerJam, PembacaanCuaca? SaatIni);

/// <summary>
/// Parser JSON Open-Meteo (tanpa jaringan, agar bisa diuji dengan string literal).
/// Satu koordinat menghasilkan objek; banyak koordinat menghasilkan ARRAY objek berurutan sama dengan permintaan.
/// </summary>
internal static class PenguraiOpenMeteo
{
    private const string FormatWaktu = "yyyy-MM-dd'T'HH:mm";

    public static IReadOnlyList<LokasiTerurai> Urai(string json)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(json); }
        catch (JsonException ex) { throw new GalatCuacaException("Respons layanan cuaca tidak dapat dibaca.", ex); }

        using (doc)
        {
            var akar = doc.RootElement;
            try
            {
                if (akar.ValueKind == JsonValueKind.Array)
                    return akar.EnumerateArray().Select(UraiLokasi).ToList();
                return [UraiLokasi(akar)];
            }
            catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or FormatException)
            {
                throw new GalatCuacaException("Format respons layanan cuaca tidak sesuai.", ex);
            }
        }
    }

    /// <summary>Pesan alasan dari JSON galat Open-Meteo ({"error":true,"reason":...}); null jika bukan galat.</summary>
    public static string? AlasanGalat(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var a = doc.RootElement;
            if (a.ValueKind == JsonValueKind.Object && a.TryGetProperty("error", out var e) && e.ValueKind == JsonValueKind.True)
                return a.TryGetProperty("reason", out var r) && r.ValueKind == JsonValueKind.String ? r.GetString() : "tanpa keterangan";
        }
        catch (JsonException) { }
        return null;
    }

    private static LokasiTerurai UraiLokasi(JsonElement lokasi)
    {
        if (lokasi.ValueKind != JsonValueKind.Object) throw new FormatException("Lokasi bukan objek.");
        if (lokasi.TryGetProperty("error", out var e) && e.ValueKind == JsonValueKind.True)
        {
            string alasan = lokasi.TryGetProperty("reason", out var r) && r.ValueKind == JsonValueKind.String ? r.GetString()! : "tanpa keterangan";
            throw new GalatCuacaException($"Layanan cuaca menolak permintaan: {alasan}");
        }

        var perJam = new List<PembacaanCuaca>();
        if (lokasi.TryGetProperty("hourly", out var h) && h.ValueKind == JsonValueKind.Object)
        {
            var waktu = h.GetProperty("time");
            var suhu = h.GetProperty("temperature_2m");
            var rh = h.GetProperty("relative_humidity_2m");
            h.TryGetProperty("apparent_temperature", out var semu);
            h.TryGetProperty("uv_index", out var uv);
            h.TryGetProperty("direct_normal_irradiance", out var dni);
            for (int i = 0; i < waktu.GetArrayLength(); i++)
            {
                var p = Buat(waktu[i], Ambil(suhu, i), Ambil(rh, i), Ambil(semu, i), Ambil(uv, i), Ambil(dni, i));
                if (p is not null) perJam.Add(p);
            }
        }

        PembacaanCuaca? saatIni = null;
        if (lokasi.TryGetProperty("current", out var c) && c.ValueKind == JsonValueKind.Object && c.TryGetProperty("time", out var wc))
        {
            saatIni = Buat(wc, Skalar(c, "temperature_2m"), Skalar(c, "relative_humidity_2m"),
                Skalar(c, "apparent_temperature"), Skalar(c, "uv_index"), Skalar(c, "direct_normal_irradiance"));
        }
        return new LokasiTerurai(perJam, saatIni);
    }

    private static double? Ambil(JsonElement larik, int i) =>
        larik.ValueKind == JsonValueKind.Array && i < larik.GetArrayLength() && larik[i].ValueKind == JsonValueKind.Number
            ? larik[i].GetDouble() : null;

    private static double? Skalar(JsonElement obj, string nama) =>
        obj.TryGetProperty(nama, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;

    /// <summary>Jam dengan suhu atau RH kosong, atau di luar rentang valid <see cref="PembacaanCuaca"/>, dilewati (null).</summary>
    private static PembacaanCuaca? Buat(JsonElement waktu, double? suhu, double? rh, double? semu, double? uv, double? dni = null)
    {
        if (suhu is null || rh is null || waktu.ValueKind != JsonValueKind.String) return null;
        if (!PembacaanCuaca.SuhuDanKelembapanValid(suhu.Value, rh.Value)) return null;
        if (semu is { } s && !double.IsFinite(s)) semu = null;
        if (uv is { } u && !double.IsFinite(u)) uv = null;
        if (dni is { } d && (!double.IsFinite(d) || d < 0)) dni = null;
        if (!DateTime.TryParseExact(waktu.GetString(), FormatWaktu, CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
            return null;
        return new PembacaanCuaca(DateTime.SpecifyKind(t, DateTimeKind.Unspecified), suhu.Value, rh.Value, semu, uv, dni);
    }
}
