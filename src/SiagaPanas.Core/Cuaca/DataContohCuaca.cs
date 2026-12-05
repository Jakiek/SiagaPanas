using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Cuaca;

/// <summary>
/// Data contoh deterministik "hari panas" untuk demo dan mode offline.
/// Faktor siang f(h) = max(0, sin(π·(h−5)/18)) untuk jam 05–23, selain itu 0 (puncak 1 pada 14.00).
/// Suhu = 27 + f·(9 + 0,4·(hariKe mod 3) + selisihTitik); RH = 82 − 37·f; UV = 10·f; suhu semu = suhu + 3·f.
/// Puncak ≈ 36 °C dan RH ≈ 45 % pada 14.00 (heat index Bahaya); pagi 05.00 27 °C dan RH 82 % (Waspada).
/// selisihTitik (−0,6…+0,6 °C, dari koordinat) membuat kota berbeda tidak identik di Jelajah Kota.
/// Variasi hari dan titik dikalikan f, jadi malam dan pagi buta selalu 27 °C / 82 % (heat index Waspada).
/// Hari ke-0 = <c>hariMulai</c> (bawaan: hari ini WIB).
/// </summary>
public sealed class DataContohCuaca(DateOnly? hariMulai = null, Func<DateTime>? sekarangWib = null) : IPenyediaCuaca
{
    private readonly Func<DateTime> _sekarang = sekarangWib ?? WaktuWib.Sekarang;

    public Task<HasilPrakiraan> PrakiraanPerJamAsync(Koordinat k, int hari = 7, CancellationToken ct = default) =>
        Task.FromResult(Buat(k, hari));

    public Task<IReadOnlyList<HasilPrakiraan>> PrakiraanBanyakAsync(IReadOnlyList<Koordinat> daftar, int hari = 7, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<HasilPrakiraan>>(daftar.Select(k => Buat(k, hari)).ToList());

    public Task<KondisiSaatIni> KondisiSaatIniAsync(Koordinat k, CancellationToken ct = default)
    {
        var sekarang = _sekarang();
        var jam = new DateTime(sekarang.Year, sekarang.Month, sekarang.Day, sekarang.Hour, 0, 0, DateTimeKind.Unspecified);
        int hariKe = (int)(jam.Date - Mulai().ToDateTime(TimeOnly.MinValue)).TotalDays;
        return Task.FromResult(new KondisiSaatIni(Pembacaan(jam, Math.Max(0, hariKe), SelisihTitik(k)), DateTimeOffset.Now, SumberData.DataContoh));
    }

    private DateOnly Mulai() => hariMulai ?? DateOnly.FromDateTime(_sekarang());

    private HasilPrakiraan Buat(Koordinat k, int hari)
    {
        int n = Math.Clamp(hari, 1, 16);
        var awal = Mulai().ToDateTime(TimeOnly.MinValue);
        double selisih = SelisihTitik(k);
        var data = new List<PembacaanCuaca>(n * 24);
        for (int d = 0; d < n; d++)
            for (int h = 0; h < 24; h++)
                data.Add(Pembacaan(awal.AddDays(d).AddHours(h), d, selisih));
        return new HasilPrakiraan(data, DateTimeOffset.Now, SumberData.DataContoh);
    }

    private static PembacaanCuaca Pembacaan(DateTime waktu, int hariKe, double selisih)
    {
        double f = Faktor(waktu.Hour);
        double suhu = 27 + f * (9 + 0.4 * (hariKe % 3) + selisih);
        double rh = 82 - 37 * f;
        return new PembacaanCuaca(DateTime.SpecifyKind(waktu, DateTimeKind.Unspecified),
            Math.Round(suhu, 1), Math.Round(rh, 1), Math.Round(suhu + 3 * f, 1), Math.Round(10 * f, 1),
            RadiasiLangsung(waktu.Hour));
    }

    /// <summary>Radiasi langsung (DNI, W/m²) contoh: 0 di luar 06.00–18.00, puncak 700 W/m² pukul 12.00 (kurva sinus).</summary>
    internal static double RadiasiLangsung(int jam) =>
        jam is > 6 and < 18 ? Math.Round(700 * Math.Sin(Math.PI * (jam - 6) / 12.0), 0) : 0;

    private static double Faktor(int jam) => jam is >= 5 and <= 23 ? Math.Max(0, Math.Sin(Math.PI * (jam - 5) / 18.0)) : 0;

    private static double SelisihTitik(Koordinat k)
    {
        long kode = Math.Abs((long)Math.Round(k.Lat * 100) + (long)Math.Round(k.Lon * 100));
        return ((int)(kode % 7) - 3) * 0.2;
    }
}
