using SiagaPanas.App.Ui.Dialog;
using SiagaPanas.App.Ui.Kontrol;
using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui;

/// <summary>
/// Cangkang aplikasi: sidebar menu (sesuai Pengguna.MenuTersedia), header, dan satu halaman aktif.
/// Ditampilkan dengan ShowDialog: hasil Retry = Keluar (kembali ke Dialog Masuk), selain itu aplikasi berakhir.
/// </summary>
public sealed class FormUtama : Form
{
    private readonly KonteksAplikasi _konteks;
    private readonly Pengguna _pengguna;
    private readonly Dictionary<HalamanId, HalamanBasis> _cache = [];
    private readonly Dictionary<HalamanId, TombolMenu> _tombolMenu = [];
    private readonly Panel _host = new() { Dock = DockStyle.Fill, BackColor = Tema.Latar };
    private readonly Label _judulHalaman = Tema.BuatLabel("");
    private readonly Label _labelMode = Tema.BuatLabel("");
    private HalamanBasis? _aktif;
    private HalamanId? _idAktif;

    public FormUtama(KonteksAplikasi konteks)
    {
        ArgumentNullException.ThrowIfNull(konteks);
        _konteks = konteks;
        _pengguna = konteks.PenggunaAktif ?? throw new InvalidOperationException("Belum ada pengguna yang masuk.");

        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "SiagaPanas";
        Font = Tema.Dasar;
        BackColor = Tema.Latar;
        MinimumSize = new Size(1100, 720);
        ClientSize = new Size(1280, 780);
        StartPosition = FormStartPosition.CenterScreen;

        var akar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        akar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        akar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        akar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        akar.Controls.Add(BuatSidebar(), 0, 0);
        akar.Controls.Add(BuatKolomKanan(), 1, 0);
        Controls.Add(akar);
        ResumeLayout(true);

        PerbaruiLabelMode();
        _konteks.ModeBerubah += SaatModeBerubah;
        _konteks.Navigasi = (id, parameter) => BukaHalaman(id, parameter);
        Shown += (_, _) =>
        {
            var menu = _pengguna.MenuTersedia();
            if (menu.Count > 0) BukaHalaman(menu[0]);
        };
        FormClosing += SaatFormClosing;
    }

    // ------------------------------------------------------------------ Tata letak

    private Control BuatSidebar()
    {
        var sidebar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, BackColor = Tema.Sidebar, Margin = Padding.Empty,
        };
        sidebar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var logo = new Label
        {
            Text = "SiagaPanas", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            Font = Tema.JudulHalaman, ForeColor = Color.White, Padding = new Padding(16, 0, 0, 0), Margin = Padding.Empty,
        };
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        sidebar.Controls.Add(logo, 0, 0);

        int baris = 1;
        foreach (var id in _pengguna.MenuTersedia())
        {
            var tombol = new TombolMenu { Text = Tema.NamaHalaman(id), TabIndex = baris - 1 };
            var idTetap = id;
            tombol.Click += (_, _) => BukaHalaman(idTetap);
            _tombolMenu[id] = tombol;
            sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            sidebar.Controls.Add(tombol, 0, baris++);
        }

        // Pengisi + versi di dasar sidebar.
        sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sidebar.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = Tema.Sidebar, Margin = Padding.Empty }, 0, baris++);
        var versi = new Label
        {
            Text = "Versi " + Application.ProductVersion.Split('+')[0], Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            Font = Tema.Kecil, ForeColor = Tema.SidebarTeks, Padding = new Padding(16, 0, 0, 0), Margin = Padding.Empty,
        };
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        sidebar.Controls.Add(versi, 0, baris);
        sidebar.RowCount = baris + 1;
        return sidebar;
    }

    private Control BuatKolomKanan()
    {
        var kolom = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
        kolom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kolom.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        kolom.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kolom.Controls.Add(BuatHeader(), 0, 0);
        kolom.Controls.Add(_host, 0, 1);
        return kolom;
    }

    private Control BuatHeader()
    {
        var header = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Kartu, Margin = Padding.Empty };
        header.Paint += (_, e) =>
        {
            using var pena = new Pen(Tema.BorderKartu);
            e.Graphics.DrawLine(pena, 0, header.Height - 1, header.Width, header.Height - 1);
        };

        var tata = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, BackColor = Color.Transparent,
            Padding = new Padding(16, 0, 12, 0), Margin = Padding.Empty,
        };
        tata.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++) tata.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tata.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _judulHalaman.Font = Tema.JudulHalaman;
        _judulHalaman.Anchor = AnchorStyles.Left;
        _judulHalaman.Margin = Padding.Empty;

        var pengguna = Tema.BuatLabel($"{_pengguna.Nama} ({Tema.NamaPeran(_pengguna.Peran)})", sekunder: true);
        pengguna.Anchor = AnchorStyles.Left;
        pengguna.Margin = new Padding(8, 0, 12, 0);

        _labelMode.Anchor = AnchorStyles.Left;
        _labelMode.Margin = new Padding(0, 0, 12, 0);

        var pengaturan = new TombolSekunder { Text = "Pengaturan", Anchor = AnchorStyles.Left, TabIndex = 100 };
        pengaturan.Click += (_, _) => BukaPengaturan();
        var keluar = new TombolSekunder { Text = "Keluar", Anchor = AnchorStyles.Left, TabIndex = 101 };
        keluar.Click += (_, _) => Keluar();

        tata.Controls.Add(_judulHalaman, 0, 0);
        tata.Controls.Add(pengguna, 1, 0);
        tata.Controls.Add(_labelMode, 2, 0);
        tata.Controls.Add(pengaturan, 3, 0);
        tata.Controls.Add(keluar, 4, 0);
        header.Controls.Add(tata);
        return header;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        // Layar kecil (mis. 1366x768 @125%): jangan memaksa jendela lebih besar dari area kerja.
        var area = Screen.FromControl(this).WorkingArea;
        MinimumSize = new Size(Math.Min(MinimumSize.Width, area.Width), Math.Min(MinimumSize.Height, area.Height));
        if (Width > area.Width || Height > area.Height) WindowState = FormWindowState.Maximized;
    }

    // ------------------------------------------------------------------ Navigasi

    /// <summary>Membuka halaman tanpa menunggu. Galat apa pun dicatat; tidak pernah melempar.</summary>
    public void BukaHalaman(HalamanId id, object? parameter = null)
    {
        if (IsDisposed) return;
        _ = BukaHalamanAsync(id, parameter);
    }

    /// <summary>False jika pengguna membatalkan karena ada perubahan belum disimpan.</summary>
    public async Task<bool> BukaHalamanAsync(HalamanId id, object? parameter = null)
    {
        try
        {
            if (!_pengguna.MenuTersedia().Contains(id)) return false;
            if (!BolehMeninggalkanHalaman()) return false;

            if (!_cache.TryGetValue(id, out var halaman))
            {
                halaman = PabrikHalaman.Buat(id, _konteks);
                _cache[id] = halaman;
            }

            if (!ReferenceEquals(_aktif, halaman))
            {
                _host.SuspendLayout();
                _host.Controls.Clear();
                halaman.Dock = DockStyle.Fill;
                _host.Controls.Add(halaman);
                _host.ResumeLayout(true);
            }
            _aktif = halaman;
            _idAktif = id;
            _judulHalaman.Text = halaman.Judul;
            foreach (var (kunci, tombol) in _tombolMenu) tombol.Aktif = kunci == id;

            if (parameter is not null) halaman.TerimaParameter(parameter);
            await halaman.MuatDenganAmanAsync();
            return true;
        }
        catch (Exception ex)
        {
            PencatatGalat.Catat("Gagal membuka halaman " + id, ex);
            MessageBox.Show(this, "Halaman tidak dapat dibuka. Rincian dicatat di data/galat.log.", "SiagaPanas",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    private bool BolehMeninggalkanHalaman()
    {
        if (_aktif is not { PunyaPerubahanBelumDisimpan: true }) return true;
        var jawab = MessageBox.Show(this, "Ada perubahan yang belum disimpan. Tinggalkan halaman ini dan buang perubahan?",
            "Perubahan belum disimpan", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        return jawab == DialogResult.Yes;
    }

    // ------------------------------------------------------------------ Header

    private void PerbaruiLabelMode()
    {
        if (_konteks.PakaiDataContoh)
        {
            _labelMode.Text = "Data contoh";
            _labelMode.Font = Tema.Tebal;
            _labelMode.ForeColor = Tema.Aksen;
        }
        else
        {
            _labelMode.Text = "Data langsung";
            _labelMode.Font = Tema.Dasar;
            _labelMode.ForeColor = Tema.TeksSekunder;
        }
    }

    private async void SaatModeBerubah(object? sender, EventArgs e)
    {
        try
        {
            PerbaruiLabelMode();
            // Halaman lain dimuat ulang saat dibuka berikutnya; halaman aktif dimuat ulang sekarang.
            if (_aktif is not null) await _aktif.MuatDenganAmanAsync();
        }
        catch (Exception ex)
        {
            PencatatGalat.Catat("Gagal memuat ulang setelah mode berubah", ex);
        }
    }

    private void BukaPengaturan()
    {
        using var dialog = new DialogPengaturan(_konteks.Konfigurasi, _konteks);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (dialog.KoneksiBerubah)
        {
            MessageBox.Show(this, "Pengaturan koneksi disimpan. Keluar dari aplikasi lalu buka lagi agar koneksi baru dipakai.",
                "Pengaturan", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void Keluar()
    {
        if (!BolehMeninggalkanHalaman()) return;
        _konteks.PenggunaAktif = null;
        DialogResult = DialogResult.Retry;
    }

    private void SaatFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && DialogResult != DialogResult.Retry && !BolehMeninggalkanHalaman())
            e.Cancel = true;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _konteks.ModeBerubah -= SaatModeBerubah;
        _konteks.Navigasi = null;
        base.OnFormClosed(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            // Halaman yang sedang tidak tampil tidak dimiliki _host, jadi dilepas manual.
            foreach (var halaman in _cache.Values) halaman.Dispose();
            _cache.Clear();
        }
        base.Dispose(disposing);
    }
}
