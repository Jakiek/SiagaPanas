using SiagaPanas.App.Ui.Kontrol;
using SiagaPanas.Core;
using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Halaman.AksiInsiden;

/// <summary>Tab "Insiden": daftar insiden 30 hari terakhir untuk satu lokasi dan formulir catat/ubah/hapus (hapus hanya Admin).</summary>
public sealed class TabInsiden : UserControl
{
    private const int HariRiwayat = 30;
    private const int JumlahMaks = 1000;

    private readonly KonteksTab _k;
    private readonly PemilihLokasi _lokasi = new() { Width = 280, Anchor = AnchorStyles.Left };
    private readonly DataGridView _grid = new();

    private readonly DateTimePicker _tanggal = new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd/MM/yyyy", // numerik: nama bulan DateTimePicker ikut bahasa Windows
        Font = Tema.Dasar,
        Anchor = AnchorStyles.Left | AnchorStyles.Right,
        Margin = new Padding(3, 4, 3, 4),
    };
    private readonly DateTimePicker _jam = new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "HH:mm",
        ShowUpDown = true,
        Font = Tema.Dasar,
        Anchor = AnchorStyles.Left | AnchorStyles.Right,
        Margin = new Padding(3, 4, 3, 4),
    };
    private readonly ComboBox _kategori = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Font = Tema.Dasar,
        Anchor = AnchorStyles.Left | AnchorStyles.Right,
        Margin = new Padding(3, 4, 3, 4),
    };
    private readonly NumericUpDown _jumlah = new()
    {
        Minimum = 1,
        Maximum = JumlahMaks,
        Value = 1,
        Font = Tema.Dasar,
        Width = 110,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(3, 4, 3, 4),
    };
    private readonly TextBox _tindakan = new()
    {
        Multiline = true,
        AcceptsReturn = true,
        ScrollBars = ScrollBars.Vertical,
        MaxLength = Insiden.TindakanMaksimal,
        Height = 96,
        Font = Tema.Dasar,
        Anchor = AnchorStyles.Left | AnchorStyles.Right,
        Margin = new Padding(3, 4, 3, 4),
    };
    private readonly Label _modeForm = Tema.BuatLabel("Insiden baru", sekunder: true);
    private readonly TombolPrimer _simpan = new() { Text = "Simpan" };
    private readonly TombolSekunder _baru = new() { Text = "Baru" };
    private readonly TombolSekunder _hapus = new() { Text = "Hapus" };
    private readonly Label _kosong = Tema.BuatLabel("", sekunder: true);

    private readonly KategoriInsiden[] _daftarKategori = Enum.GetValues<KategoriInsiden>();
    private readonly Dictionary<int, Insiden> _baris = [];
    private Insiden? _terpilih;
    private int? _lokasiIdSebelumnya;
    private bool _mengisi;
    private bool _kotor;
    private bool _admin;

    /// <summary>True jika formulir berisi isian yang belum disimpan.</summary>
    public bool PunyaPerubahan => _kotor;

    public TabInsiden(KonteksTab k)
    {
        ArgumentNullException.ThrowIfNull(k);
        _k = k;
        Dock = DockStyle.Fill;
        BackColor = Color.Transparent;

        foreach (var kat in _daftarKategori) _kategori.Items.Add(NamaKategoriInsiden.Nama(kat));
        _kategori.SelectedIndex = 0;
        _kosong.Margin = new Padding(3, 8, 3, 8);
        _kosong.Visible = false;
        _modeForm.Font = Tema.Kecil;
        BangunGrid();

        var judulLokasi = Tema.BuatLabel("Lokasi", tebal: true);
        judulLokasi.Anchor = AnchorStyles.Left;
        var petunjuk = Tema.BuatLabel($"Menampilkan insiden {HariRiwayat} hari terakhir.", sekunder: true);
        petunjuk.Font = Tema.Kecil;
        petunjuk.Anchor = AnchorStyles.Left;
        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
        };
        bar.Controls.Add(judulLokasi);
        bar.Controls.Add(_lokasi);
        bar.Controls.Add(petunjuk);

        var kiri = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent, Margin = new Padding(0, 6, 8, 0) };
        kiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kiri.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        kiri.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kiri.Controls.Add(_kosong, 0, 0);
        kiri.Controls.Add(_grid, 0, 1);

        var kartu = new Kartu { Judul = "Catat insiden", Dock = DockStyle.Fill, Margin = new Padding(0, 6, 0, 0) };
        kartu.Isi.AutoScroll = true;
        kartu.Isi.Controls.Add(BangunForm());

        var isi = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent, Margin = Padding.Empty };
        isi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        isi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        isi.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        isi.Controls.Add(kiri, 0, 0);
        isi.Controls.Add(kartu, 1, 0);

        var akar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent, Margin = Padding.Empty };
        akar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        akar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        akar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        akar.Controls.Add(bar, 0, 0);
        akar.Controls.Add(isi, 0, 1);
        Controls.Add(akar);

        // Tandai formulir kotor saat pengguna mengubah isian.
        _tanggal.ValueChanged += (_, _) => Kotori();
        _jam.ValueChanged += (_, _) => Kotori();
        _kategori.SelectedIndexChanged += (_, _) => Kotori();
        _jumlah.ValueChanged += (_, _) => Kotori();
        _tindakan.TextChanged += (_, _) => Kotori();

        _lokasi.LokasiBerubah += async (_, _) =>
        {
            if (_mengisi) return;
            if (_kotor && !Konfirmasi("Isian insiden belum disimpan. Buang dan ganti lokasi?"))
            {
                // Kembalikan pilihan lokasi lama tanpa memicu muat ulang.
                _mengisi = true;
                try { if (_lokasiIdSebelumnya is int lama) _lokasi.Pilih(lama); }
                finally { _mengisi = false; }
                return;
            }
            await _k.Jalankan(MuatDaftarAsync, "Gagal memuat insiden.");
        };
        _grid.SelectionChanged += (_, _) => BarisDipilih();
        _simpan.Click += async (_, _) => await _k.Jalankan(SimpanAsync, "Gagal menyimpan insiden.");
        _baru.Click += (_, _) =>
        {
            if (_kotor && !Konfirmasi("Isian insiden belum disimpan. Buang dan mulai insiden baru?")) return;
            KosongkanForm();
        };
        _hapus.Click += async (_, _) => await _k.Jalankan(HapusAsync, "Gagal menghapus insiden.");
    }

    private Control BangunForm()
    {
        var waktu = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, AutoSize = true, BackColor = Color.Transparent, Margin = Padding.Empty };
        waktu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        waktu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        waktu.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        waktu.Controls.Add(_tanggal, 0, 0);
        waktu.Controls.Add(_jam, 1, 0);

        var tombol = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 8, 0, 0),
        };
        tombol.Controls.Add(_simpan);
        tombol.Controls.Add(_baru);
        tombol.Controls.Add(_hapus);

        var tata = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
        };
        tata.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Tema.TambahBaris(tata, _modeForm);
        Tema.TambahBaris(tata, Tema.BuatLabel("Waktu kejadian (WIB)", tebal: true));
        Tema.TambahBaris(tata, waktu);
        Tema.TambahBaris(tata, Tema.BuatLabel("Kategori", tebal: true));
        Tema.TambahBaris(tata, _kategori);
        Tema.TambahBaris(tata, Tema.BuatLabel($"Jumlah orang (1-{JumlahMaks})", tebal: true));
        Tema.TambahBaris(tata, _jumlah);
        Tema.TambahBaris(tata, Tema.BuatLabel($"Tindakan yang dilakukan (maks. {Insiden.TindakanMaksimal} karakter)", tebal: true));
        Tema.TambahBaris(tata, _tindakan);
        Tema.TambahBaris(tata, tombol);
        return tata;
    }

    private void BangunGrid()
    {
        Tema.GayakanGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.RowTemplate.MinimumHeight = 30;
        _grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        _grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Waktu", FillWeight = 24 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Kategori", FillWeight = 20 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Orang", FillWeight = 11 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tindakan", FillWeight = 30 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Dicatat oleh", FillWeight = 17 });
    }

    /// <summary>Dipanggil saat tab ditampilkan.</summary>
    public async Task MuatAsync()
    {
        var pengguna = _k.Konteks.PenggunaAktif;
        _admin = pengguna?.Peran == Peran.Admin;
        _hapus.Visible = _admin;

        _mengisi = true;
        try
        {
            await _lokasi.MuatAsync(_k.Konteks.Db.Lokasi);
        }
        finally
        {
            _mengisi = false;
        }
        await MuatDaftarAsync();
    }

    private async Task MuatDaftarAsync()
    {
        var lokasi = _lokasi.LokasiTerpilih;
        _lokasiIdSebelumnya = lokasi?.Id;
        _mengisi = true;
        try
        {
            _grid.Rows.Clear();
            _baris.Clear();
        }
        finally
        {
            _mengisi = false;
        }
        KosongkanForm();

        if (lokasi is null)
        {
            _kosong.Text = "Belum ada lokasi. Tambahkan lokasi di menu Lokasi Saya.";
            _kosong.Visible = true;
            return;
        }

        var sekarang = WaktuWib.Sekarang();
        var daftar = await _k.Konteks.Db.Insiden.PerLokasiAsync(lokasi.Id, sekarang.AddDays(-HariRiwayat), sekarang.Date.AddDays(1));
        var nama = await NamaPenggunaAsync();
        if (IsDisposed) return;

        _mengisi = true;
        _grid.SuspendLayout();
        try
        {
            foreach (var i in daftar.OrderByDescending(x => x.Waktu))
            {
                string oleh = i.DicatatOleh is int id ? nama.GetValueOrDefault(id) ?? $"Pengguna #{id}" : "-";
                int indeks = _grid.Rows.Add(
                    i.Waktu.ToString("dd MMM yyyy HH:mm", Tema.Budaya),
                    NamaKategoriInsiden.Nama(i.Kategori),
                    i.JumlahOrang.ToString(Tema.Budaya),
                    string.IsNullOrWhiteSpace(i.Tindakan) ? "-" : i.Tindakan,
                    oleh);
                _grid.Rows[indeks].Tag = i.Id;
                _baris[i.Id] = i;
            }
            _grid.ClearSelection();
            _grid.CurrentCell = null;
        }
        finally
        {
            _grid.ResumeLayout();
            _mengisi = false;
        }

        _kosong.Visible = daftar.Count == 0;
        if (daftar.Count == 0) _kosong.Text = $"Tidak ada insiden dalam {HariRiwayat} hari terakhir di lokasi ini.";
    }

    /// <summary>id → nama pengguna untuk kolom "Dicatat oleh". Gagal memuat tidak menggagalkan daftar insiden.</summary>
    private async Task<Dictionary<int, string>> NamaPenggunaAsync()
    {
        try
        {
            var semua = await _k.Konteks.Db.Pengguna.SemuaAsync();
            return semua.GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.First().Nama);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            PencatatGalat.Catat("Gagal memuat nama pengguna untuk daftar insiden", ex);
            return [];
        }
    }

    private void BarisDipilih()
    {
        if (_mengisi || !_grid.Focused || _grid.CurrentRow is not { Tag: int id } || !_baris.TryGetValue(id, out var insiden)) return;
        if (_terpilih?.Id == id) return;
        if (_kotor && !Konfirmasi("Isian insiden belum disimpan. Buang dan buka insiden yang dipilih?"))
        {
            // Kembalikan seleksi ke baris sebelumnya.
            _mengisi = true;
            try
            {
                _grid.ClearSelection();
                foreach (DataGridViewRow r in _grid.Rows)
                {
                    if (r.Tag is int rid && rid == _terpilih?.Id)
                    {
                        r.Selected = true;
                        _grid.CurrentCell = r.Cells[0];
                    }
                }
            }
            finally
            {
                _mengisi = false;
            }
            return;
        }
        IsiForm(insiden);
    }

    private void IsiForm(Insiden i)
    {
        _mengisi = true;
        try
        {
            _terpilih = i;
            _tanggal.Value = i.Waktu.Date;
            _jam.Value = i.Waktu;
            _kategori.SelectedIndex = Array.IndexOf(_daftarKategori, i.Kategori);
            _jumlah.Value = Math.Clamp(i.JumlahOrang, (int)_jumlah.Minimum, (int)_jumlah.Maximum);
            _tindakan.Text = i.Tindakan;
            _modeForm.Text = $"Mengubah insiden {i.Waktu.ToString("dd MMM yyyy HH:mm", Tema.Budaya)}";
            _kotor = false;
        }
        finally
        {
            _mengisi = false;
        }
        PerbaruiTombol();
    }

    private void KosongkanForm()
    {
        _mengisi = true;
        try
        {
            _terpilih = null;
            var sekarang = WaktuWib.Sekarang();
            _tanggal.Value = sekarang.Date;
            _jam.Value = new DateTime(sekarang.Year, sekarang.Month, sekarang.Day, sekarang.Hour, sekarang.Minute, 0);
            _kategori.SelectedIndex = 0;
            _jumlah.Value = 1;
            _tindakan.Clear();
            _modeForm.Text = "Insiden baru";
            _kotor = false;
            _grid.ClearSelection();
        }
        finally
        {
            _mengisi = false;
        }
        PerbaruiTombol();
    }

    private void PerbaruiTombol() => _hapus.Enabled = _admin && _terpilih is not null;

    private void Kotori()
    {
        if (!_mengisi) _kotor = true;
    }

    private async Task SimpanAsync()
    {
        var lokasi = _lokasi.LokasiTerpilih;
        if (lokasi is null)
        {
            _k.Peringatan("Pilih lokasi dulu.");
            return;
        }
        if (_kategori.SelectedIndex < 0)
        {
            _k.Peringatan("Pilih kategori insiden.");
            return;
        }

        var waktu = DateTime.SpecifyKind(_tanggal.Value.Date + _jam.Value.TimeOfDay, DateTimeKind.Unspecified);
        waktu = new DateTime(waktu.Year, waktu.Month, waktu.Day, waktu.Hour, waktu.Minute, 0, DateTimeKind.Unspecified);
        if (waktu > WaktuWib.Sekarang().AddMinutes(1))
        {
            _k.Peringatan("Waktu insiden tidak boleh di masa depan.");
            return;
        }

        Insiden insiden;
        try
        {
            var kategori = _daftarKategori[_kategori.SelectedIndex];
            int jumlah = (int)_jumlah.Value;
            string tindakan = _tindakan.Text.Trim();
            insiden = _terpilih is null
                ? new Insiden(0, lokasi.Id, waktu, kategori, jumlah, tindakan, _k.Konteks.PenggunaAktif?.Id)
                : new Insiden(_terpilih.Id, _terpilih.LokasiId, waktu, kategori, jumlah, tindakan, _terpilih.DicatatOleh);
        }
        catch (ArgumentException ex)
        {
            _k.Peringatan(NamaKategoriInsiden.PesanBersih(ex));
            return;
        }

        await _k.Konteks.Db.Insiden.SimpanAsync(insiden);
        _kotor = false;
        await MuatDaftarAsync();
        _k.Info("Insiden disimpan.");
    }

    private async Task HapusAsync()
    {
        if (!_admin)
        {
            _k.Peringatan("Hanya Admin yang dapat menghapus insiden.");
            return;
        }
        if (_terpilih is null) return;
        var ya = MessageBox.Show(FindForm(),
            $"Hapus insiden {NamaKategoriInsiden.Nama(_terpilih.Kategori)} pada {_terpilih.Waktu.ToString("dd MMM yyyy HH:mm", Tema.Budaya)}? Tindakan ini tidak dapat dibatalkan.",
            "Hapus insiden", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (ya != DialogResult.Yes) return;

        await _k.Konteks.Db.Insiden.HapusAsync(_terpilih.Id);
        _kotor = false;
        await MuatDaftarAsync();
        _k.Info("Insiden dihapus.");
    }

    private bool Konfirmasi(string pesan) =>
        MessageBox.Show(FindForm(), pesan, "Perubahan belum disimpan", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
}
