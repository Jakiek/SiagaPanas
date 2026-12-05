using System.ComponentModel;
using SiagaPanas.App.Ui.Kontrol;
using SiagaPanas.Core.Model;
using SiagaPanas.Data;

namespace SiagaPanas.App.Ui.Dialog;

/// <summary>
/// D2. Tab Koneksi (uji + simpan ke appsettings.json), Mode (data contoh), dan Pengguna (hanya Admin yang sudah masuk).
/// Tanpa konteks (sebelum login) hanya Koneksi dan Mode yang tampil. Tombol Simpan menulis berkas;
/// aksi di tab Pengguna langsung berlaku di database.
/// </summary>
public sealed class DialogPengaturan : DialogBasis
{
    private const string TeksMenguji = "Menguji koneksi…";

    private readonly KonfigurasiAplikasi _konfig;
    private readonly KonteksAplikasi? _konteks;
    private readonly string _koneksiAwal;

    private readonly TabControl _tab = new() { Dock = DockStyle.Fill, Font = Tema.Dasar };
    private readonly TextBox _host = Tema.BuatKotakTeks();
    private readonly NumericUpDown _port = new()
    {
        Minimum = 1, Maximum = 65535, Value = 5432, Font = Tema.Dasar, Anchor = AnchorStyles.Left,
        Width = 100, Margin = new Padding(3, 4, 3, 4),
    };
    private readonly TextBox _database = Tema.BuatKotakTeks();
    private readonly TextBox _user = Tema.BuatKotakTeks();
    private readonly TextBox _password = Tema.BuatKotakTeks(sandi: true);
    private readonly CheckBox _tampilPassword = new() { Text = "Tampilkan password", AutoSize = true, Font = Tema.Dasar, Anchor = AnchorStyles.Left };
    private readonly TombolSekunder _uji = new() { Text = "Uji koneksi" };
    private readonly Label _hasilUji = Tema.BuatLabel("");
    private readonly CheckBox _centangDemo = new()
    {
        Text = "Gunakan data contoh (mode demo/offline)", AutoSize = true, Font = Tema.Dasar,
        Anchor = AnchorStyles.Left, Margin = new Padding(3, 3, 3, 8),
    };

    // Tab Pengguna
    private DataGridView? _grid;
    private TombolSekunder? _btnUbah, _btnAktif, _btnReset;

    /// <summary>True jika connection string berbeda dari saat dialog dibuka (perlu muat ulang/mulai ulang).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool KoneksiBerubah { get; private set; }

    /// <param name="konfigurasi">Konfigurasi yang diubah (dan disimpan) dialog ini.</param>
    /// <param name="konteks">Null sebelum login. Jika Admin sudah masuk, tab Pengguna ditampilkan.</param>
    /// <param name="pesanAwal">Pesan galat di tab Koneksi (mis. hasil uji koneksi yang gagal saat startup).</param>
    public DialogPengaturan(KonfigurasiAplikasi konfigurasi, KonteksAplikasi? konteks = null, string? pesanAwal = null)
        : base("Pengaturan", new Size(740, 580), "Simpan", "Tutup")
    {
        ArgumentNullException.ThrowIfNull(konfigurasi);
        _konfig = konfigurasi;
        _konteks = konteks;
        _koneksiAwal = konfigurasi.ConnectionString;

        Isi.Padding = new Padding(12);
        _tab.TabPages.Add(BuatTabKoneksi());
        _tab.TabPages.Add(BuatTabMode());
        if (konteks?.PenggunaAktif?.BolehMengelolaPengguna() == true) _tab.TabPages.Add(BuatTabPengguna());
        Isi.Controls.Add(_tab);

        _host.Text = konfigurasi.Host;
        _port.Value = Math.Clamp(konfigurasi.Port, 1, 65535);
        _database.Text = konfigurasi.Database;
        _user.Text = konfigurasi.Username;
        _password.Text = konfigurasi.Password;
        _centangDemo.Checked = konteks?.PakaiDataContoh ?? konfigurasi.PakaiDataContoh;

        if (konfigurasi.DariLingkungan)
        {
            foreach (Control c in new Control[] { _host, _port, _database, _user, _password, _tampilPassword }) c.Enabled = false;
        }

        if (!string.IsNullOrWhiteSpace(pesanAwal)) TampilkanHasilUji(pesanAwal, berhasil: false);

        Shown += async (_, _) =>
        {
            if (_grid is not null) await JalankanAmanAsync(MuatPenggunaAsync, "Gagal memuat daftar pengguna.");
        };
    }

    // ------------------------------------------------------------------ Tab Koneksi

    private TabPage BuatTabKoneksi()
    {
        var halaman = BuatHalaman("Koneksi");
        var tata = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent };
        tata.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tata.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void BarisPenuh(Control isi)
        {
            tata.RowCount += 1;
            tata.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tata.Controls.Add(isi, 0, tata.RowCount - 1);
            tata.SetColumnSpan(isi, 2);
        }

        void Baris(string label, Control isi)
        {
            tata.RowCount += 1;
            tata.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var l = Tema.BuatLabel(label);
            l.Anchor = AnchorStyles.Left;
            l.Margin = new Padding(3, 3, 12, 3);
            tata.Controls.Add(l, 0, tata.RowCount - 1);
            tata.Controls.Add(isi, 1, tata.RowCount - 1);
        }

        if (_konfig.DariLingkungan)
        {
            var env = Tema.BuatLabel($"Variabel lingkungan {KonfigurasiAplikasi.NamaEnv} aktif dan mengalahkan isian di bawah. " +
                "Hapus variabel itu untuk memakai pengaturan ini. Tombol Uji koneksi menguji koneksi dari variabel tersebut.");
            env.MaximumSize = new Size(640, 0);
            env.ForeColor = Tema.WarnaLevel(LevelRisiko.SangatWaspada);
            env.Margin = new Padding(3, 0, 3, 10);
            BarisPenuh(env);
        }

        Baris("Host", _host);
        Baris("Port", _port);
        Baris("Database", _database);
        Baris("User", _user);
        Baris("Password", _password);
        Baris("", _tampilPassword);

        _tampilPassword.CheckedChanged += (_, _) => _password.UseSystemPasswordChar = !_tampilPassword.Checked;
        _uji.Click += async (_, _) => await UjiKoneksiAsync();
        _uji.Anchor = AnchorStyles.Left;
        Baris("", _uji);

        _hasilUji.MaximumSize = new Size(560, 0);
        _hasilUji.Margin = new Padding(3, 8, 3, 3);
        Baris("", _hasilUji);

        var catatan = Tema.BuatLabel("Pengaturan disimpan ke appsettings.json di samping aplikasi (password tersimpan sebagai teks biasa di komputer ini).", sekunder: true);
        catatan.Font = Tema.Kecil;
        catatan.MaximumSize = new Size(640, 0);
        catatan.Margin = new Padding(3, 12, 3, 3);
        BarisPenuh(catatan);

        // Filler agar baris-baris tidak meregang.
        tata.RowCount += 1;
        tata.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _host.TabIndex = 0;
        _port.TabIndex = 1;
        _database.TabIndex = 2;
        _user.TabIndex = 3;
        _password.TabIndex = 4;
        _tampilPassword.TabIndex = 5;
        _uji.TabIndex = 6;
        halaman.Controls.Add(tata);
        return halaman;
    }

    private bool ValidasiKoneksi()
    {
        if (string.IsNullOrWhiteSpace(_host.Text)) return TolakKoneksi("Host wajib diisi.", _host);
        if (string.IsNullOrWhiteSpace(_database.Text)) return TolakKoneksi("Nama database wajib diisi.", _database);
        if (string.IsNullOrWhiteSpace(_user.Text)) return TolakKoneksi("User wajib diisi.", _user);
        if (string.Equals(_password.Text, KonfigurasiAplikasi.PasswordContoh, StringComparison.OrdinalIgnoreCase))
            return TolakKoneksi("Ganti \"GANTI_PASSWORD\" dengan password PostgreSQL Anda.", _password);
        return true;
    }

    private bool TolakKoneksi(string pesan, Control fokus)
    {
        _tab.SelectedIndex = 0;
        TampilkanGalat(pesan);
        fokus.Focus();
        return false;
    }

    private void TampilkanHasilUji(string pesan, bool berhasil)
    {
        _hasilUji.Text = pesan;
        _hasilUji.ForeColor = Tema.WarnaLevel(berhasil ? LevelRisiko.Aman : LevelRisiko.Bahaya);
    }

    private async Task UjiKoneksiAsync()
    {
        SembunyikanPesan();
        string cs;
        if (_konfig.DariLingkungan)
        {
            cs = _konfig.ConnectionString;
        }
        else
        {
            if (!ValidasiKoneksi()) return;
            cs = KonfigurasiAplikasi.Bangun(_host.Text.Trim(), (int)_port.Value, _database.Text.Trim(), _user.Text.Trim(), _password.Text);
        }

        _hasilUji.ForeColor = Tema.TeksSekunder;
        _hasilUji.Text = TeksMenguji;
        await JalankanAmanAsync(async () =>
        {
            var hasil = await new BasisData(cs).UjiKoneksiAsync();
            TampilkanHasilUji(hasil.Pesan, hasil.Berhasil);
        }, "Uji koneksi gagal.");
        // Jika galat tak terduga, JalankanAmanAsync sudah mengisi pesan di bawah form; bersihkan status "menguji".
        if (_hasilUji.Text == TeksMenguji) TampilkanHasilUji("Uji koneksi gagal. Rincian ada di data/galat.log.", berhasil: false);
    }

    // ------------------------------------------------------------------ Tab Mode

    private TabPage BuatTabMode()
    {
        var halaman = BuatHalaman("Mode");
        var tata = Tema.BuatTataVertikal();
        Tema.TambahBaris(tata, _centangDemo);
        var info = Tema.BuatLabel("Mode contoh memakai data cuaca tetap (skenario hari panas) tanpa internet. " +
            "Cocok untuk demo atau saat offline. Data cuaca asli memakai Open-Meteo dan tersimpan di cache lokal sebagai cadangan.", sekunder: true);
        info.MaximumSize = new Size(640, 0);
        Tema.TambahBaris(tata, info);
        halaman.Controls.Add(tata);
        return halaman;
    }

    private static TabPage BuatHalaman(string judul) => new(judul)
    {
        Padding = new Padding(12),
        BackColor = Tema.Kartu,
        UseVisualStyleBackColor = false,
    };

    // ------------------------------------------------------------------ Tab Pengguna (Admin)

    private TabPage BuatTabPengguna()
    {
        var halaman = BuatHalaman("Pengguna");
        _grid = new DataGridView { Dock = DockStyle.Fill, TabIndex = 0 };
        Tema.GayakanGrid(_grid);
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Username", HeaderText = "Username", FillWeight = 25 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Nama", HeaderText = "Nama", FillWeight = 40 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Peran", HeaderText = "Peran", FillWeight = 17 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", HeaderText = "Status", FillWeight = 18 });
        _grid.SelectionChanged += (_, _) => PerbaruiTombolPengguna();

        var tambah = new TombolPrimer { Text = "Tambah", TabIndex = 0 };
        _btnUbah = new TombolSekunder { Text = "Ubah", TabIndex = 1 };
        _btnAktif = new TombolSekunder { Text = "Nonaktifkan", TabIndex = 2 };
        _btnReset = new TombolSekunder { Text = "Reset password", TabIndex = 3 };
        var muat = new TombolSekunder { Text = "Muat ulang", TabIndex = 4 };
        tambah.Click += async (_, _) => await JalankanAmanAsync(TambahPenggunaAsync, "Gagal menambah pengguna.");
        _btnUbah.Click += async (_, _) => await JalankanAmanAsync(UbahPenggunaAsync, "Gagal mengubah pengguna.");
        _btnAktif.Click += async (_, _) => await JalankanAmanAsync(UbahStatusAsync, "Gagal mengubah status pengguna.");
        _btnReset.Click += async (_, _) => await JalankanAmanAsync(ResetPasswordAsync, "Gagal mengatur ulang password.");
        muat.Click += async (_, _) => await JalankanAmanAsync(MuatPenggunaAsync, "Gagal memuat daftar pengguna.");

        var tombol = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, FlowDirection = FlowDirection.LeftToRight,
            BackColor = Color.Transparent, Margin = new Padding(0, 8, 0, 0), TabIndex = 1,
        };
        tombol.Controls.AddRange([tambah, _btnUbah, _btnAktif, _btnReset, muat]);

        var tata = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        tata.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tata.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tata.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tata.Controls.Add(_grid, 0, 0);
        tata.Controls.Add(tombol, 0, 1);
        halaman.Controls.Add(tata);
        PerbaruiTombolPengguna();
        return halaman;
    }

    private Pengguna? Terpilih => _grid is { SelectedRows.Count: > 0 } ? _grid.SelectedRows[0].Tag as Pengguna : null;

    private bool EDiriSendiri(Pengguna p) => _konteks?.PenggunaAktif?.Id == p.Id;

    private void PerbaruiTombolPengguna()
    {
        if (_btnUbah is null || _btnAktif is null || _btnReset is null) return;
        var p = Terpilih;
        _btnUbah.Enabled = p is not null;
        _btnReset.Enabled = p is not null;
        _btnAktif.Text = p is { Aktif: false } ? "Aktifkan" : "Nonaktifkan";
        // Admin tidak boleh menonaktifkan dirinya sendiri.
        _btnAktif.Enabled = p is not null && !EDiriSendiri(p);
    }

    private async Task MuatPenggunaAsync()
    {
        if (_grid is null || _konteks is null) return;
        int? pilihId = Terpilih?.Id;
        var daftar = await _konteks.Db.Pengguna.SemuaAsync();
        if (IsDisposed) return;
        _grid.Rows.Clear();
        foreach (var p in daftar.OrderBy(x => x.Username, StringComparer.Ordinal))
        {
            int i = _grid.Rows.Add(p.Username, p.Nama, Tema.NamaPeran(p.Peran), p.Aktif ? "Aktif" : "Nonaktif");
            _grid.Rows[i].Tag = p;
            if (!p.Aktif) _grid.Rows[i].DefaultCellStyle.ForeColor = Tema.TeksSekunder;
        }
        _grid.ClearSelection();
        foreach (DataGridViewRow baris in _grid.Rows)
        {
            if ((baris.Tag as Pengguna)?.Id != pilihId) continue;
            baris.Selected = true;
            break;
        }
        PerbaruiTombolPengguna();
    }

    private async Task TambahPenggunaAsync()
    {
        using var dialog = new DialogPengguna(_konteks!);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        await MuatPenggunaAsync();
        TampilkanInfo("Pengguna ditambahkan.");
    }

    private async Task UbahPenggunaAsync()
    {
        var p = Terpilih;
        if (p is null) return;
        using var dialog = new DialogPengguna(_konteks!, p);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        await MuatPenggunaAsync();
        TampilkanInfo("Perubahan disimpan.");
    }

    private Task ResetPasswordAsync()
    {
        var p = Terpilih;
        if (p is null) return Task.CompletedTask;
        using var dialog = new DialogResetPassword(_konteks!, p);
        if (dialog.ShowDialog(this) == DialogResult.OK) TampilkanInfo($"Password {p.Username} diatur ulang.");
        return Task.CompletedTask;
    }

    private async Task UbahStatusAsync()
    {
        var p = Terpilih;
        if (p is null) return;
        if (EDiriSendiri(p))
        {
            TampilkanGalat("Anda tidak dapat menonaktifkan akun sendiri.");
            return;
        }
        bool aktifkan = !p.Aktif;
        if (!aktifkan)
        {
            var jawab = MessageBox.Show(this, $"Nonaktifkan pengguna \"{p.Username}\"? Ia tidak bisa masuk lagi sampai diaktifkan.",
                "Konfirmasi", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (jawab != DialogResult.Yes) return;
        }

        var repo = _konteks!.Db.Pengguna;
        var segar = await repo.AmbilAsync(p.Id);
        if (segar is null)
        {
            TampilkanGalat("Pengguna sudah tidak ada.");
            await MuatPenggunaAsync();
            return;
        }
        segar.Aktif = aktifkan;
        await repo.SimpanAsync(segar);
        await MuatPenggunaAsync();
        TampilkanInfo(aktifkan ? "Pengguna diaktifkan." : "Pengguna dinonaktifkan.");
    }

    // ------------------------------------------------------------------ Simpan

    protected override bool Validasi() => _konfig.DariLingkungan || ValidasiKoneksi();

    protected override async Task<bool> ProsesOkAsync()
    {
        var lama = (_konfig.Host, _konfig.Port, _konfig.Database, _konfig.Username, _konfig.Password, _konfig.PakaiDataContoh);
        _konfig.Host = _host.Text.Trim();
        _konfig.Port = (int)_port.Value;
        _konfig.Database = _database.Text.Trim();
        _konfig.Username = _user.Text.Trim();
        _konfig.Password = _password.Text;
        _konfig.PakaiDataContoh = _centangDemo.Checked;
        try
        {
            await Task.Run(_konfig.Simpan);
        }
        catch
        {
            (_konfig.Host, _konfig.Port, _konfig.Database, _konfig.Username, _konfig.Password, _konfig.PakaiDataContoh) = lama;
            throw;
        }

        KoneksiBerubah = !string.Equals(_konfig.ConnectionString, _koneksiAwal, StringComparison.Ordinal);
        if (_konteks is not null) _konteks.PakaiDataContoh = _centangDemo.Checked;
        return true;
    }
}
