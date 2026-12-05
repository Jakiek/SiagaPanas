using System.Net;
using System.Text.Json;
using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Geocoding;

public record HasilGeocoding(string Nama, string? Wilayah, string? Negara, Koordinat Koordinat);

public interface IGeocoder
{
    Task<IReadOnlyList<HasilGeocoding>> CariAsync(string nama, CancellationToken ct = default);
}

/// <summary>Geocoding Open-Meteo. Hasil Indonesia diurutkan lebih dulu (urutan asli dipertahankan di tiap kelompok).</summary>
public class OpenMeteoGeocoder(HttpClient http) : IGeocoder
{
    public const string UrlDasar = "https://geocoding-api.open-meteo.com/v1/search";
    private readonly HttpClient _http = http ?? throw new ArgumentNullException(nameof(http));

    public async Task<IReadOnlyList<HasilGeocoding>> CariAsync(string nama, CancellationToken ct = default)
    {
        string? potong = nama?.Trim();
        if (potong is null || potong.Length is < 2 or > 100)
            throw new ArgumentException("Nama tempat 2–100 karakter.", nameof(nama));

        string url = $"{UrlDasar}?name={Uri.EscapeDataString(potong)}&count=8&language=id&format=json";
        string isi;
        try
        {
            using var resp = await _http.GetAsync(url, ct);
            isi = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
                throw new GalatCuacaException(resp.StatusCode == HttpStatusCode.TooManyRequests
                    ? "Layanan pencarian tempat membatasi permintaan. Coba lagi nanti."
                    : $"Layanan pencarian tempat gagal menjawab (kode {(int)resp.StatusCode}).");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new GalatCuacaException("Layanan pencarian tempat tidak menjawab tepat waktu.");
        }
        catch (HttpRequestException ex)
        {
            throw new GalatCuacaException("Tidak dapat terhubung ke layanan pencarian tempat. Periksa koneksi internet.", ex);
        }
        return PenguraiGeocoding.Urai(isi);
    }
}

internal static class PenguraiGeocoding
{
    public static IReadOnlyList<HasilGeocoding> Urai(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("results", out var hasil) || hasil.ValueKind != JsonValueKind.Array) return [];
            var daftar = new List<(HasilGeocoding Hasil, bool Indonesia)>();
            foreach (var r in hasil.EnumerateArray())
            {
                string? nama = Teks(r, "name");
                if (string.IsNullOrWhiteSpace(nama) || !r.TryGetProperty("latitude", out var la) || !r.TryGetProperty("longitude", out var lo)
                    || la.ValueKind != JsonValueKind.Number || lo.ValueKind != JsonValueKind.Number) continue;
                double lat = la.GetDouble(), lon = lo.GetDouble();
                if (lat is < -90 or > 90 || lon is < -180 or > 180) continue;
                daftar.Add((new HasilGeocoding(nama, Teks(r, "admin1"), Teks(r, "country"), new Koordinat(lat, lon)),
                    string.Equals(Teks(r, "country_code"), "ID", StringComparison.OrdinalIgnoreCase)));
            }
            return daftar.OrderByDescending(x => x.Indonesia).Select(x => x.Hasil).ToList();
        }
        catch (JsonException ex)
        {
            throw new GalatCuacaException("Respons layanan pencarian tempat tidak dapat dibaca.", ex);
        }
    }

    private static string? Teks(JsonElement e, string nama) =>
        e.TryGetProperty(nama, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
