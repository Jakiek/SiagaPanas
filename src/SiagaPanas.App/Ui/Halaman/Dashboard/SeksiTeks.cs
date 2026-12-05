namespace SiagaPanas.App.Ui.Halaman.Dashboard;

/// <summary>
/// Satu "kartu" teks di halaman Tentang: judul lalu paragraf, butir, tautan, dan tabel yang ditumpuk dari atas ke bawah.
/// Lebar ditetapkan lewat <see cref="AturLebar"/> (semua label membungkus di lebar itu); tinggi mengikuti isi.
/// </summary>
internal sealed class SeksiTeks : FlowLayoutPanel
{
    private readonly Label _judul;
    private readonly Action<string> _bukaTautan;
    private readonly List<Label> _teks = [];
    private readonly List<TabelTeks> _tabel = [];
    private int _lebar;

    public SeksiTeks(string judul, Action<string> bukaTautan)
    {
        _bukaTautan = bukaTautan ?? throw new ArgumentNullException(nameof(bukaTautan));
        DoubleBuffered = true;
        ResizeRedraw = true;
        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Tema.Kartu;
        Padding = new Padding(16, 12, 16, 8);
        Margin = new Padding(0, 0, 0, 12);

        _judul = new Label
        {
            Text = judul, AutoSize = true, Font = Tema.JudulKartu, ForeColor = Tema.TeksUtama,
            BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, 8), UseMnemonic = false,
        };
        Controls.Add(_judul);
        _teks.Add(_judul);
    }

    public Label Paragraf(string teks, bool sekunder = false, bool tebal = false, int indent = 0)
    {
        var label = new Label
        {
            Text = teks, AutoSize = true, Font = tebal ? Tema.Tebal : Tema.Dasar,
            ForeColor = sekunder ? Tema.TeksSekunder : Tema.TeksUtama, BackColor = Color.Transparent,
            Margin = new Padding(indent, 0, 0, 8), UseMnemonic = false,
        };
        Tambah(label);
        return label;
    }

    /// <summary>Butir berpoin. (Tanpa indentasi gantung: baris lanjutan rata dengan butir.)</summary>
    public Label Butir(string teks) => Paragraf("•  " + teks, indent: 8);

    /// <summary>
    /// Label dengan tautan. Setiap pasangan (potongan, url) menjadikan potongan teks itu bisa diklik.
    /// Hanya URL https yang dibuka.
    /// </summary>
    public LinkLabel Tautan(string teks, params (string Potongan, string Url)[] tautan)
    {
        var label = new LinkLabel
        {
            Text = teks, AutoSize = true, Font = Tema.Dasar, ForeColor = Tema.TeksUtama, BackColor = Color.Transparent,
            LinkColor = Tema.Aksen, ActiveLinkColor = Tema.AksenHover, VisitedLinkColor = Tema.AksenHover,
            Margin = new Padding(8, 0, 0, 8), UseMnemonic = false,
        };
        foreach (var (potongan, url) in tautan)
        {
            int awal = teks.IndexOf(potongan, StringComparison.Ordinal);
            if (awal < 0 || !url.StartsWith("https://", StringComparison.Ordinal)) continue;
            label.Links.Add(awal, potongan.Length, url);
        }
        label.LinkClicked += (_, e) =>
        {
            if (e.Link?.LinkData is string url) _bukaTautan(url);
        };
        Tambah(label);
        return label;
    }

    public void TambahTabel(TabelTeks tabel)
    {
        Controls.Add(tabel);
        _tabel.Add(tabel);
        if (_lebar > 0) tabel.AturLebar(LebarIsi() - tabel.Margin.Horizontal);
    }

    /// <summary>Membuang semua isi kecuali judul (untuk dibangun ulang).</summary>
    public void KosongkanIsi()
    {
        foreach (var c in Controls.Cast<Control>().Where(c => !ReferenceEquals(c, _judul)).ToList())
        {
            Controls.Remove(c);
            c.Dispose();
        }
        _teks.RemoveAll(l => !ReferenceEquals(l, _judul));
        _tabel.Clear();
    }

    public void AturLebar(int lebar)
    {
        _lebar = lebar;
        MinimumSize = new Size(lebar, 0);
        MaximumSize = new Size(lebar, 0);
        foreach (var l in _teks) l.MaximumSize = new Size(Math.Max(100, LebarIsi() - l.Margin.Horizontal), 0);
        foreach (var t in _tabel) t.AturLebar(LebarIsi() - t.Margin.Horizontal);
    }

    private int LebarIsi() => _lebar - Padding.Horizontal - 2;

    private void Tambah(Label label)
    {
        Controls.Add(label);
        _teks.Add(label);
        if (_lebar > 0) label.MaximumSize = new Size(Math.Max(100, LebarIsi() - label.Margin.Horizontal), 0);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pena = new Pen(Tema.BorderKartu);
        e.Graphics.DrawRectangle(pena, 0, 0, Width - 1, Height - 1);
    }
}
