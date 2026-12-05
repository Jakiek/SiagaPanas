using System.Globalization;
using System.Net;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Cuaca;

/// <summary>Penyedia cuaca dari Open-Meteo (CC BY 4.0; atribusi ada di halaman Tentang).</summary>
public class OpenMeteoPenyediaCuaca(HttpClient http) : IPenyediaCuaca
{
    public const string UrlDasar = "https://api.open-meteo.com/v1/forecast";
    private const string Variabel = "temperature_2m,relative_humidity_2m,apparent_temperature,uv_index,direct_normal_irradiance";

    private readonly HttpClient _http = http ?? throw new ArgumentNullException(nameof(http));

    public async Task<HasilPrakiraan> PrakiraanPerJamAsync(Koordinat k, int hari = 7, CancellationToken ct = default)
    {
        var hasil = await PrakiraanBanyakAsync([k], hari, ct);
        return hasil[0];
    }

    public async Task<IReadOnlyList<HasilPrakiraan>> PrakiraanBanyakAsync(IReadOnlyList<Koordinat> daftar, int hari = 7, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(daftar);
        if (daftar.Count == 0) return [];
        var lokasi = await AmbilAsync(daftar, hari, ct);
        var diambil = DateTimeOffset.Now;
        return lokasi.Select(l => new HasilPrakiraan(l.PerJam, diambil, SumberData.Langsung)).ToList();
    }

    public async Task<KondisiSaatIni> KondisiSaatIniAsync(Koordinat k, CancellationToken ct = default)
    {
        var lokasi = (await AmbilAsync([k], 1, ct))[0];
        var sekarang = lokasi.SaatIni ?? lokasi.PerJam.OrderBy(p => Math.Abs((p.Waktu - WaktuWib.Sekarang()).Ticks)).FirstOrDefault()
            ?? throw new GalatCuacaException("Layanan cuaca tidak mengirim data kondisi saat ini.");
        return new KondisiSaatIni(sekarang, DateTimeOffset.Now, SumberData.Langsung);
    }

    /// <summary>Menyusun URL permintaan (internal agar bisa diuji).</summary>
    internal static string BuatUrl(IReadOnlyList<Koordinat> daftar, int hari)
    {
        var inv = CultureInfo.InvariantCulture;
        string lat = string.Join(",", daftar.Select(k => k.Lat.ToString("0.######", inv)));
        string lon = string.Join(",", daftar.Select(k => k.Lon.ToString("0.######", inv)));
        int hariOk = Math.Clamp(hari, 1, 16);
        return $"{UrlDasar}?latitude={lat}&longitude={lon}&hourly={Variabel}&current={Variabel}" +
               $"&forecast_days={hariOk.ToString(inv)}&timezone=Asia%2FJakarta";
    }

    private async Task<IReadOnlyList<LokasiTerurai>> AmbilAsync(IReadOnlyList<Koordinat> daftar, int hari, CancellationToken ct)
    {
        string url = BuatUrl(daftar, hari);
        string isi;
        try
        {
            using var resp = await _http.GetAsync(url, ct);
            isi = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
            {
                string? alasan = PenguraiOpenMeteo.AlasanGalat(isi);
                throw new GalatCuacaException(resp.StatusCode == HttpStatusCode.TooManyRequests
                    ? "Layanan cuaca membatasi permintaan. Coba lagi beberapa menit lagi."
                    : alasan is not null
                        ? $"Layanan cuaca menolak permintaan: {alasan}"
                        : $"Layanan cuaca gagal menjawab (kode {(int)resp.StatusCode}).");
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new GalatCuacaException("Layanan cuaca tidak menjawab tepat waktu. Periksa koneksi internet.");
        }
        catch (HttpRequestException ex)
        {
            throw new GalatCuacaException("Tidak dapat terhubung ke layanan cuaca. Periksa koneksi internet.", ex);
        }

        var hasil = PenguraiOpenMeteo.Urai(isi);
        if (hasil.Count != daftar.Count)
            throw new GalatCuacaException("Jumlah lokasi pada respons layanan cuaca tidak sesuai permintaan.");
        return hasil;
    }
}
