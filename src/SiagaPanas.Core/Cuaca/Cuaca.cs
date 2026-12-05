using System.Globalization;
using System.Text.Json;
using SiagaPanas.Core.Model;
namespace SiagaPanas.Core.Cuaca;

public interface IPenyediaCuaca
{
    Task<IReadOnlyList<PembacaanCuaca>> PrakiraanPerJamAsync(Koordinat k, int hari = 2, CancellationToken ct = default);
}

public class OpenMeteoPenyediaCuaca(HttpClient http) : IPenyediaCuaca
{
    public async Task<IReadOnlyList<PembacaanCuaca>> PrakiraanPerJamAsync(Koordinat k, int hari = 2, CancellationToken ct = default)
    {
        var inv = CultureInfo.InvariantCulture;
        string url = $"https://api.open-meteo.com/v1/forecast?latitude={k.Lat.ToString(inv)}&longitude={k.Lon.ToString(inv)}" +
                     $"&hourly=temperature_2m,relative_humidity_2m,apparent_temperature&forecast_days={hari}&timezone=Asia%2FJakarta";
        using var doc = JsonDocument.Parse(await http.GetStringAsync(url, ct));
        var h = doc.RootElement.GetProperty("hourly");
        var w = h.GetProperty("time"); var t = h.GetProperty("temperature_2m");
        var rh = h.GetProperty("relative_humidity_2m"); var a = h.GetProperty("apparent_temperature");
        var hasil = new List<PembacaanCuaca>();
        for (int i = 0; i < w.GetArrayLength(); i++)
        {
            if (t[i].ValueKind != JsonValueKind.Number || rh[i].ValueKind != JsonValueKind.Number) continue;
            hasil.Add(new(DateTime.Parse(w[i].GetString()!, inv), t[i].GetDouble(), rh[i].GetDouble(),
                a[i].ValueKind == JsonValueKind.Number ? a[i].GetDouble() : null));
        }
        return hasil;
    }
}
