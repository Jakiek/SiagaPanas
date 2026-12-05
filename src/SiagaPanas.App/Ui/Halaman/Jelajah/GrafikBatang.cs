using ScottPlot;

namespace SiagaPanas.App.Ui.Halaman.Jelajah;

/// <summary>Satu batang pada grafik: label sumbu X, nilai, dan warna (mis. warna level risiko).</summary>
public readonly record struct DataBatang(string Label, double Nilai, ScottPlot.Color Warna);

/// <summary>
/// Pembantu grafik batang ScottPlot yang dipakai Jelajah Kota (heat index maks per kota) dan Laporan (hari per level):
/// satu batang per butir, diwarnai per batang, label di sumbu X, nilai di atas batang. Hanya memakai ScottPlot (tanpa WinForms),
/// jadi bisa dirender ke PNG untuk uji di luar Windows.
/// </summary>
public static class GrafikBatang
{
    private static readonly System.Globalization.CultureInfo Budaya = new("id-ID");

    public static ScottPlot.Color DariHex(string hex) => ScottPlot.Color.FromHex(hex);

    public static ScottPlot.Color DariRgb(byte r, byte g, byte b) => new(r, g, b);

    public static void Gambar(Plot plot, IReadOnlyList<DataBatang> data, string judulSumbuY, string formatNilai, double rotasiLabelDerajat = 0)
    {
        ArgumentNullException.ThrowIfNull(plot);
        ArgumentNullException.ThrowIfNull(data);
        plot.Clear();
        plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericManual([]);

        if (data.Count == 0)
        {
            plot.Axes.SetLimits(-0.5, 1.5, 0, 1);
            plot.YLabel(judulSumbuY);
            return;
        }

        var batang = new List<Bar>(data.Count);
        for (int i = 0; i < data.Count; i++)
        {
            batang.Add(new Bar
            {
                Position = i,
                Value = data[i].Nilai,
                FillColor = data[i].Warna,
                Size = 0.7,
                LineWidth = 0,
                Label = data[i].Nilai.ToString(formatNilai, Budaya),
            });
        }
        var plotBatang = plot.Add.Bars(batang);
        plotBatang.ValueLabelStyle.Bold = true;
        plotBatang.ValueLabelStyle.FontSize = 12;

        var tanda = new ScottPlot.Tick[data.Count];
        for (int i = 0; i < data.Count; i++) tanda[i] = new ScottPlot.Tick(i, data[i].Label);
        plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericManual(tanda);
        plot.Axes.Bottom.MajorTickStyle.Length = 0;
        plot.Axes.Bottom.TickLabelStyle.FontSize = 12;
        plot.Axes.Left.TickLabelStyle.FontSize = 12;
        plot.Axes.Bottom.MinimumSize = rotasiLabelDerajat == 0 ? 40 : 90; // ruang label; tanpa ini label miring terpotong
        plot.Grid.XAxisStyle.IsVisible = false;
        if (rotasiLabelDerajat != 0)
        {
            plot.Axes.Bottom.TickLabelStyle.Rotation = (float)rotasiLabelDerajat;
            plot.Axes.Bottom.TickLabelStyle.Alignment = Alignment.MiddleRight;
        }

        double maks = Math.Max(1, data.Max(d => d.Nilai));
        plot.Axes.SetLimits(-0.6, data.Count - 0.4, 0, maks * 1.18);
        plot.YLabel(judulSumbuY);
        plot.Axes.Left.Label.FontSize = 12;
    }
}
