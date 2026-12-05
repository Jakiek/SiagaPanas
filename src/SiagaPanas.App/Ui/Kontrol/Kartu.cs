using System.ComponentModel;
namespace SiagaPanas.App.Ui.Kontrol;

/// <summary>Panel putih ber-border dengan judul (opsional) dan area isi. Tambahkan kontrol ke <see cref="Isi"/>.</summary>
public class Kartu : Panel
{
    private readonly Label _judul;

    /// <summary>Area isi kartu (Dock Fill di bawah judul).</summary>
    public Panel Isi { get; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Judul
    {
        get => _judul.Text;
        set
        {
            _judul.Text = value ?? "";
            _judul.Visible = !string.IsNullOrEmpty(_judul.Text);
        }
    }

    public Kartu()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Tema.Kartu;
        Padding = new Padding(12);

        _judul = new Label
        {
            AutoSize = true,
            Font = Tema.JudulKartu,
            ForeColor = Tema.TeksUtama,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 0, 8),
            Visible = false,
            Anchor = AnchorStyles.Left,
        };
        Isi = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Margin = Padding.Empty };

        var tata = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
        };
        tata.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tata.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tata.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tata.Controls.Add(_judul, 0, 0);
        tata.Controls.Add(Isi, 0, 1);
        Controls.Add(tata);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pena = new Pen(Tema.BorderKartu);
        e.Graphics.DrawRectangle(pena, 0, 0, Width - 1, Height - 1);
    }
}
