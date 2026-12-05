using System.ComponentModel;
using System.Drawing.Drawing2D;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Kontrol;

/// <summary>Label bulat berwarna sesuai level risiko. <c>Level = null</c> menampilkan "-" abu-abu.</summary>
public sealed class LencanaLevel : Control
{
    private LevelRisiko? _level;

    public LencanaLevel()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint
            | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Font = Tema.Tebal;
        Margin = new Padding(3);
        TabStop = false;
        AutoSize = true;
        Text = "-";
        Size = GetPreferredSize(Size.Empty);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public LevelRisiko? Level
    {
        get => _level;
        set
        {
            _level = value;
            Text = value is null ? "-" : Tema.NamaLevel(value.Value);
            Invalidate();
        }
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var teks = TextRenderer.MeasureText(string.IsNullOrEmpty(Text) ? "-" : Text, Font);
        return new Size(teks.Width + 24, teks.Height + 10);
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        if (AutoSize) Size = GetPreferredSize(Size.Empty);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Color warna = _level is null ? Tema.TeksSekunder : Tema.WarnaLevel(_level.Value);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var kotak = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using (var jalur = Tema.KotakBulat(kotak, Math.Min(Height / 2f, 12f)))
        using (var kuas = new SolidBrush(warna))
        {
            e.Graphics.FillPath(kuas, jalur);
        }
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Tema.TeksKontras(warna),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
    }
}
