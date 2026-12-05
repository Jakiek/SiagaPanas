using ScottPlot.WinForms;
using SiagaPanas.App.Ui.Kontrol;
using SiagaPanas.Core.Model;
using SpWarna = ScottPlot.Color;

namespace SiagaPanas.App.Ui.Halaman.Dashboard;

/// <summary>Kartu berisi grafik ScottPlot heat index per jam, dengan pita warna level NOAA di latar dan garis "sekarang".</summary>
internal sealed class KartuGrafikHeatIndex : Kartu
{
    private const string JudulDasar = "Heat index per jam, 7 hari ke depan";

    private readonly FormsPlot _plot = new() { Dock = DockStyle.Fill };

    public KartuGrafikHeatIndex()
    {
        Judul = JudulDasar;
        Isi.Controls.Add(_plot);
        _plot.Plot.FigureBackground.Color = SpWarna.FromColor(Tema.Kartu);
        Kosongkan("Belum ada data.");
    }

    /// <summary>Menggambar ulang. <paramref name="keterangan"/> (mis. "data terakhir ...") ditambahkan ke judul kartu.</summary>
    public void Tampilkan(IReadOnlyList<PenilaianRisiko> data, DateTime sekarangWib, string? keterangan = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Count == 0)
        {
            Kosongkan("Belum ada data prakiraan.");
            return;
        }

        Judul = string.IsNullOrEmpty(keterangan) ? JudulDasar : $"{JudulDasar} ({keterangan})";
        var urut = data.OrderBy(d => d.Waktu).ToList();
        double[] x = urut.Select(d => d.Waktu.ToOADate()).ToArray();
        double[] y = urut.Select(d => d.NilaiC).ToArray();

        var plot = _plot.Plot;
        plot.Clear();

        // Pita level di latar (rentang Y), digambar lebih dulu supaya garis ada di atasnya.
        foreach (var level in Enum.GetValues<LevelRisiko>())
        {
            var (bawah, atas) = BatasHeatIndex.Rentang(level);
            var pita = plot.Add.VerticalSpan(bawah ?? -100, atas ?? 200);
            pita.FillColor = SpWarna.FromColor(Tema.WarnaLevel(level)).WithAlpha(0.18);
            pita.LineWidth = 0;
            pita.LegendText = Tema.NamaLevel(level);
        }

        var garis = plot.Add.Scatter(x, y);
        garis.Color = SpWarna.FromColor(Tema.TeksUtama);
        garis.LineWidth = 2;
        garis.MarkerSize = 0;

        double xSekarang = sekarangWib.ToOADate();
        if (xSekarang >= x[0] && xSekarang <= x[^1])
        {
            var vl = plot.Add.VerticalLine(xSekarang);
            vl.Color = SpWarna.FromColor(Tema.Aksen);
            vl.LineWidth = 2;
            vl.LinePattern = ScottPlot.LinePattern.Dashed;
            vl.LegendText = "Sekarang";
        }

        plot.Axes.DateTimeTicksBottom();
        plot.YLabel("Heat index (°C)");
        double bawahY = Math.Floor(Math.Min(y.Min() - 1, 24));
        double atasY = Math.Ceiling(Math.Max(y.Max() + 3, 36));
        plot.Axes.SetLimits(x[0], x[^1] + 1.0 / 24, bawahY, atasY);
        plot.ShowLegend(ScottPlot.Alignment.UpperLeft);
        _plot.Refresh();
    }

    /// <summary>Mengosongkan grafik dan menampilkan <paramref name="pesan"/> sebagai keterangan di tengah.</summary>
    public void Kosongkan(string pesan)
    {
        Judul = JudulDasar;
        var plot = _plot.Plot;
        plot.Clear();
        plot.HideLegend();
        plot.Add.Annotation(pesan, ScottPlot.Alignment.MiddleCenter);
        _plot.Refresh();
    }
}
