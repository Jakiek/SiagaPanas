using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Halaman.Dashboard;

/// <summary>
/// Tabel kecil hanya-baca untuk halaman Tentang (dibangun dari kode). Semua kolom selebar isinya; kolom terakhir (teks panjang)
/// dibungkus menurut lebar yang tersedia lewat <see cref="AturLebar"/>. Sel level berwarna penuh sesuai Tema.
/// </summary>
internal sealed class TabelTeks : TableLayoutPanel
{
    private readonly int _jumlahKolom;
    private readonly List<Label[]> _baris = [];

    public TabelTeks(params string[] judulKolom)
    {
        if (judulKolom.Length == 0) throw new ArgumentException("Tabel butuh minimal satu kolom.", nameof(judulKolom));
        _jumlahKolom = judulKolom.Length;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        ColumnCount = _jumlahKolom;
        BackColor = Color.Transparent;
        Margin = new Padding(0, 4, 0, 8);
        CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
        for (int i = 0; i < _jumlahKolom; i++) ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var header = judulKolom.Select(j => Sel(j, tebal: true, latar: Tema.Latar)).ToArray();
        Tambah(header);
    }

    /// <summary>Menambah satu baris; jumlah sel harus sama dengan jumlah kolom.</summary>
    public void TambahBaris(params Label[] sel)
    {
        if (sel.Length != _jumlahKolom) throw new ArgumentException("Jumlah sel tidak sama dengan jumlah kolom.", nameof(sel));
        Tambah(sel);
    }

    private void Tambah(Label[] sel)
    {
        RowCount = _baris.Count + 1;
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        for (int i = 0; i < sel.Length; i++) Controls.Add(sel[i], i, _baris.Count);
        _baris.Add(sel);
    }

    /// <summary>Sel teks biasa. Dock Fill supaya tinggi sel seragam dalam satu baris.</summary>
    public static Label Sel(string teks, bool tebal = false, Color? latar = null) => new()
    {
        Text = teks,
        AutoSize = true,
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft,
        Font = tebal ? Tema.Tebal : Tema.Dasar,
        ForeColor = Tema.TeksUtama,
        BackColor = latar ?? Tema.Kartu,
        Padding = new Padding(8, 5, 8, 5),
        Margin = Padding.Empty,
        UseMnemonic = false,
    };

    /// <summary>Sel berwarna penuh untuk nama level (warna dan teks kontras dari Tema).</summary>
    public static Label SelLevel(LevelRisiko level)
    {
        var warna = Tema.WarnaLevel(level);
        var sel = Sel(Tema.NamaLevel(level), tebal: true, latar: warna);
        sel.ForeColor = Tema.TeksKontras(warna);
        sel.TextAlign = ContentAlignment.MiddleCenter;
        return sel;
    }

    /// <summary>Menetapkan lebar maksimum tabel; kolom terakhir membungkus teks di sisa lebar (minimal 140).</summary>
    public void AturLebar(int lebar)
    {
        int tetap = 0;
        for (int k = 0; k < _jumlahKolom - 1; k++)
            tetap += _baris.Max(b => b[k].GetPreferredSize(Size.Empty).Width);
        int garis = _jumlahKolom + 1; // tebal garis sel
        int sisa = Math.Max(140, lebar - tetap - garis);
        foreach (var b in _baris) b[^1].MaximumSize = new Size(sisa, 0);
    }
}
