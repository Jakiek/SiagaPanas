using System.Drawing.Drawing2D;
using System.Globalization;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui;

/// <summary>
/// Token tampilan (warna, font) dan pembantu gaya. Satu-satunya tempat nilai visual (docs/desain-ui.md).
/// Font dan warna dipakai bersama dan tidak boleh di-Dispose.
/// </summary>
public static class Tema
{
    // Warna dasar
    public static readonly Color Latar = ColorTranslator.FromHtml("#F5F6F8");
    public static readonly Color Kartu = Color.White;
    public static readonly Color BorderKartu = ColorTranslator.FromHtml("#E0E3E7");
    public static readonly Color Sidebar = ColorTranslator.FromHtml("#1F2A37");
    public static readonly Color SidebarTeks = ColorTranslator.FromHtml("#E5E7EB");
    public static readonly Color SidebarHover = ColorTranslator.FromHtml("#2B394A");
    public static readonly Color SidebarAktif = ColorTranslator.FromHtml("#F97316");
    public static readonly Color Aksen = ColorTranslator.FromHtml("#EA580C");
    public static readonly Color AksenHover = ColorTranslator.FromHtml("#C2410C");
    public static readonly Color TeksUtama = ColorTranslator.FromHtml("#111827");
    public static readonly Color TeksSekunder = ColorTranslator.FromHtml("#6B7280");
    public static readonly Color BarisGanjil = ColorTranslator.FromHtml("#F9FAFB");
    public static readonly Color BarisTerpilih = ColorTranslator.FromHtml("#FFEDD5");
    public static readonly Color Nonaktif = ColorTranslator.FromHtml("#D1D5DB");

    // Warna level risiko 0-4
    private static readonly Color[] WarnaLevelTabel =
    [
        ColorTranslator.FromHtml("#2E7D32"),
        ColorTranslator.FromHtml("#F9A825"),
        ColorTranslator.FromHtml("#EF6C00"),
        ColorTranslator.FromHtml("#C62828"),
        ColorTranslator.FromHtml("#6A1B9A"),
    ];

    // Font: satu keluarga (Segoe UI)
    private const string Keluarga = "Segoe UI";
    public static readonly Font Dasar = new(Keluarga, 10f, FontStyle.Regular);
    public static readonly Font Tebal = new(Keluarga, 10f, FontStyle.Bold);
    public static readonly Font Kecil = new(Keluarga, 9f, FontStyle.Regular);
    public static readonly Font JudulHalaman = new(Keluarga, 16f, FontStyle.Bold);
    public static readonly Font JudulKartu = new(Keluarga, 11f, FontStyle.Bold);
    public static readonly Font AngkaBesar = new(Keluarga, 20f, FontStyle.Bold);

    /// <summary>Budaya Indonesia untuk tanggal dan angka.</summary>
    public static readonly CultureInfo Budaya = new("id-ID");

    public static Color WarnaLevel(LevelRisiko level)
    {
        int i = (int)level;
        return i >= 0 && i < WarnaLevelTabel.Length ? WarnaLevelTabel[i] : TeksSekunder;
    }

    public static string NamaLevel(LevelRisiko level) => level switch
    {
        LevelRisiko.Aman => "Aman",
        LevelRisiko.Waspada => "Waspada",
        LevelRisiko.SangatWaspada => "Sangat Waspada",
        LevelRisiko.Bahaya => "Bahaya",
        LevelRisiko.BahayaEkstrem => "Bahaya Ekstrem",
        _ => "-",
    };

    /// <summary>Putih atau hampir-hitam, mana yang terbaca di atas warna latar tertentu.</summary>
    public static Color TeksKontras(Color latar)
    {
        double luminans = (0.299 * latar.R + 0.587 * latar.G + 0.114 * latar.B) / 255.0;
        return luminans > 0.6 ? TeksUtama : Color.White;
    }

    public static string NamaJenisLokasi(JenisLokasi jenis) => jenis switch
    {
        JenisLokasi.Sekolah => "Sekolah",
        JenisLokasi.Puskesmas => "Puskesmas",
        JenisLokasi.TempatKerja => "Tempat Kerja",
        JenisLokasi.Olahraga => "Lapangan/Rute Olahraga",
        _ => jenis.ToString(),
    };

    public static string NamaPeran(Peran peran) => peran switch
    {
        Peran.Admin => "Admin",
        Peran.Petugas => "Petugas",
        _ => peran.ToString(),
    };

    public static string NamaHalaman(HalamanId id) => id switch
    {
        HalamanId.Dashboard => "Dashboard",
        HalamanId.LokasiSaya => "Lokasi Saya",
        HalamanId.JadwalKegiatan => "Jadwal Kegiatan",
        HalamanId.AksiInsiden => "Aksi & Insiden",
        HalamanId.JelajahKota => "Jelajah Kota",
        HalamanId.Laporan => "Laporan",
        HalamanId.Tentang => "Tentang",
        _ => id.ToString(),
    };

    /// <summary>Label teks seragam. Pemanggil bebas mengatur Anchor/Dock/Margin.</summary>
    public static Label BuatLabel(string teks, bool tebal = false, bool sekunder = false) => new()
    {
        Text = teks,
        AutoSize = true,
        Font = tebal ? Tebal : Dasar,
        ForeColor = sekunder ? TeksSekunder : TeksUtama,
        BackColor = Color.Transparent,
        UseMnemonic = false, // "&" tampil apa adanya (mis. "Aksi & Insiden")
    };

    /// <summary>Kotak teks seragam; lebar mengikuti sel (Anchor kiri-kanan).</summary>
    public static TextBox BuatKotakTeks(bool sandi = false) => new()
    {
        Font = Dasar,
        Anchor = AnchorStyles.Left | AnchorStyles.Right,
        UseSystemPasswordChar = sandi,
        Margin = new Padding(3, 4, 3, 4),
    };

    /// <summary>Tata letak satu kolom (lebar penuh) yang barisnya bertambah lewat <see cref="TambahBaris"/>.</summary>
    public static TableLayoutPanel BuatTataVertikal()
    {
        var tata = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 0,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
        };
        tata.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return tata;
    }

    /// <summary>Menambah satu baris (tinggi otomatis) berisi kontrol di bawah baris sebelumnya.</summary>
    public static void TambahBaris(TableLayoutPanel tata, Control kontrol)
    {
        tata.RowCount += 1;
        tata.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tata.Controls.Add(kontrol, 0, tata.RowCount - 1);
    }

    /// <summary>Gaya DataGridView seragam: hanya-baca, pilih satu baris penuh, tanpa header baris, kolom mengisi lebar.</summary>
    public static void GayakanGrid(DataGridView grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        grid.ReadOnly = true;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.RowHeadersVisible = false;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.AllowUserToOrderColumns = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BackgroundColor = Kartu;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = BorderKartu;
        grid.Font = Dasar;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = 34;
        grid.RowTemplate.Height = 30;

        var header = grid.ColumnHeadersDefaultCellStyle;
        header.BackColor = Latar;
        header.ForeColor = TeksUtama;
        header.Font = Tebal;
        header.SelectionBackColor = Latar;
        header.SelectionForeColor = TeksUtama;
        header.Alignment = DataGridViewContentAlignment.MiddleLeft;
        header.Padding = new Padding(6, 0, 6, 0);

        var isi = grid.DefaultCellStyle;
        isi.BackColor = Kartu;
        isi.ForeColor = TeksUtama;
        isi.SelectionBackColor = BarisTerpilih;
        isi.SelectionForeColor = TeksUtama;
        isi.Padding = new Padding(6, 0, 6, 0);

        grid.AlternatingRowsDefaultCellStyle.BackColor = BarisGanjil;
        grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = BarisTerpilih;
        grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = TeksUtama;
    }

    /// <summary>Persegi bulat untuk lencana dan kartu kustom. Pemanggil wajib men-Dispose path-nya.</summary>
    internal static GraphicsPath KotakBulat(RectangleF r, float radius)
    {
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var path = new GraphicsPath();
        if (d <= 0)
        {
            path.AddRectangle(r);
            return path;
        }
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
