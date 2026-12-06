using System.ComponentModel;
namespace SiagaPanas.App.Ui.Kontrol;

/// <summary>Dasar tombol datar seragam.</summary>
public abstract class TombolDasar : Button
{
    private readonly Color _latar;
    private readonly Color _teks;
    private readonly Color _hover;

    protected TombolDasar(Color latar, Color teks, Color hover, Color? border)
    {
        _latar = latar;
        _teks = teks;
        _hover = hover;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = border is null ? 0 : 1;
        if (border is not null) FlatAppearance.BorderColor = border.Value;
        FlatAppearance.MouseOverBackColor = hover;
        FlatAppearance.MouseDownBackColor = hover;
        Font = Tema.Dasar;
        Cursor = Cursors.Hand;
        UseVisualStyleBackColor = false;
        UseMnemonic = false; // "&" tampil apa adanya (mis. "Simpan & cek")
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MinimumSize = new Size(96, 34);
        Padding = new Padding(10, 0, 10, 0);
        Margin = new Padding(4);
        TerapkanWarna();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        TerapkanWarna();
    }

    private void TerapkanWarna()
    {
        BackColor = Enabled ? _latar : Tema.Nonaktif;
        ForeColor = Enabled ? _teks : Tema.TeksSekunder;
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
    }
}

/// <summary>Tombol aksi utama (oranye).</summary>
public sealed class TombolPrimer : TombolDasar
{
    public TombolPrimer() : base(Tema.Aksen, Color.White, Tema.AksenHover, null) { }
}

/// <summary>Tombol aksi sekunder (putih ber-border).</summary>
public sealed class TombolSekunder : TombolDasar
{
    public TombolSekunder() : base(Color.White, Tema.TeksUtama, Tema.BarisTerpilih, Tema.BorderKartu) { }
}

/// <summary>Tombol menu sidebar; <see cref="Aktif"/> menandai halaman yang sedang dibuka.</summary>
public sealed class TombolMenu : Button
{
    private bool _aktif;

    public TombolMenu()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        FlatAppearance.MouseOverBackColor = Tema.SidebarHover;
        FlatAppearance.MouseDownBackColor = Tema.SidebarHover;
        UseVisualStyleBackColor = false;
        UseMnemonic = false;
        Font = Tema.Dasar;
        TextAlign = ContentAlignment.MiddleLeft;
        Padding = new Padding(16, 0, 0, 0);
        Cursor = Cursors.Hand;
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
        TerapkanWarna();
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Aktif
    {
        get => _aktif;
        set
        {
            _aktif = value;
            TerapkanWarna();
        }
    }

    private void TerapkanWarna()
    {
        BackColor = _aktif ? Tema.SidebarAktif : Tema.Sidebar;
        ForeColor = _aktif ? Color.White : Tema.SidebarTeks;
        FlatAppearance.MouseOverBackColor = _aktif ? Tema.SidebarAktif : Tema.SidebarHover;
        Font = _aktif ? Tema.Tebal : Tema.Dasar;
    }
}
