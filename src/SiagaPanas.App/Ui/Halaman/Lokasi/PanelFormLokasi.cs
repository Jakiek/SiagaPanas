using SiagaPanas.App.Ui.Kontrol;
using SiagaPanas.Core.Geocoding;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Halaman;

/// <summary>
/// Form detail lokasi (nama, jenis, alamat, pencarian tempat, koordinat, kelompok rentan) untuk halaman Lokasi Saya.
/// Hanya UI: tidak menyentuh database atau jaringan. Pencarian diminta lewat <see cref="CariDiminta"/>, hasilnya diisi halaman
/// lewat <see cref="TampilkanHasilCari"/>.
/// </summary>
internal sealed class PanelFormLokasi : UserControl
{
    // [placeholder: koordinat awal form lokasi baru = pusat Yogyakarta; pengguna menggantinya lewat pencarian tempat atau mengetik]
    private const decimal LatAwal = -7.795580m;
    private const decimal LonAwal = 110.369490m;
    private const int NamaMaks = 80;
    // [placeholder: batas panjang alamat 200 karakter; kolom database bertipe text tanpa batas]
    private const int AlamatMaks = 200;
    private const decimal RentanMaks = 100000m;

    private readonly TextBox _nama = Tema.BuatKotakTeks();
    private readonly ComboBox _jenis = PembantuFormHalaman.BuatCombo();
    private readonly TextBox _alamat = Tema.BuatKotakTeks();
    private readonly TextBox _cari = Tema.BuatKotakTeks();
    private readonly TombolSekunder _tombolCari = new() { Text = "Cari" };
    private readonly ListBox _hasil = new();
    private readonly NumericUpDown _lat = PembantuFormHalaman.BuatAngka(-90m, 90m, 6, 0.0001m);
    private readonly NumericUpDown _lon = PembantuFormHalaman.BuatAngka(-180m, 180m, 6, 0.0001m);
    private readonly List<(KategoriRentan Kategori, NumericUpDown Angka)> _rentan = [];
    private readonly List<Control> _kontrolCari = [];

    private bool _mengisi;
    private bool _bisaUbah = true;

    /// <summary>Dipicu saat pengguna mengubah isi form (bukan saat diisi lewat kode).</summary>
    public event EventHandler? Berubah;

    /// <summary>Dipicu saat pengguna meminta pencarian tempat; argumen = teks pencarian (sudah di-trim).</summary>
    public event EventHandler<string>? CariDiminta;

    public PanelFormLokasi()
    {
        Dock = DockStyle.Fill;
        AutoScroll = true;
        BackColor = Tema.Kartu;
        Font = Tema.Dasar;

        var tata = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
            Padding = new Padding(0, 0, 8, 0),
        };
        tata.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tata.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _nama.MaxLength = NamaMaks;
        PembantuFormHalaman.IsiCombo(_jenis, Enum.GetValues<JenisLokasi>().Select(j => (j, Tema.NamaJenisLokasi(j))));
        _alamat.Multiline = true;
        _alamat.Height = 54;
        _alamat.MaxLength = AlamatMaks;
        _alamat.ScrollBars = ScrollBars.Vertical;
        _cari.MaxLength = 100;
        _hasil.Font = Tema.Dasar;
        _hasil.IntegralHeight = false;
        _hasil.Height = 88;
        _hasil.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        _hasil.Margin = new Padding(3, 4, 3, 4);
        _hasil.FormattingEnabled = true;
        _hasil.Format += (_, e) => e.Value = e.ListItem is HasilGeocoding h ? FormatHasil(h) : e.Value;

        TambahBaris(tata, "Nama", _nama);
        TambahBaris(tata, "Jenis", _jenis);
        TambahBaris(tata, "Alamat", _alamat, sejajarAtas: true);

        // Baris pencarian: kotak teks + tombol Cari.
        var barisCari = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
        };
        barisCari.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        barisCari.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        barisCari.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _tombolCari.Anchor = AnchorStyles.Left;
        _tombolCari.Margin = new Padding(6, 2, 0, 2);
        barisCari.Controls.Add(_cari, 0, 0);
        barisCari.Controls.Add(_tombolCari, 1, 0);
        _kontrolCari.AddRange([TambahBaris(tata, "Cari tempat", barisCari), barisCari]);
        _kontrolCari.AddRange([TambahBaris(tata, "Hasil pencarian", _hasil, sejajarAtas: true), _hasil]);

        var koordinat = PembantuFormHalaman.BuatGridPasangan([("Lintang", _lat), ("Bujur", _lon)], 2);
        TambahBaris(tata, "Koordinat", koordinat);

        // Tabel kelompok rentan: 5 kategori x jumlah orang, dua pasang per baris.
        var judulRentan = Tema.BuatLabel("Kelompok rentan (jumlah orang)", tebal: true);
        judulRentan.Margin = new Padding(3, 14, 3, 4);
        int baris = tata.RowCount++;
        tata.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tata.Controls.Add(judulRentan, 0, baris);
        tata.SetColumnSpan(judulRentan, 2);

        var butirRentan = new List<(string, Control)>();
        foreach (var kategori in Enum.GetValues<KategoriRentan>())
        {
            var angka = PembantuFormHalaman.BuatAngka(0m, RentanMaks, 0, 1m);
            _rentan.Add((kategori, angka));
            butirRentan.Add((PembantuFormHalaman.NamaKategoriRentan(kategori), angka));
        }
        var gridRentan = PembantuFormHalaman.BuatGridPasangan(butirRentan, 2);
        baris = tata.RowCount++;
        tata.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tata.Controls.Add(gridRentan, 0, baris);
        tata.SetColumnSpan(gridRentan, 2);

        Controls.Add(tata);

        // Peristiwa
        _nama.TextChanged += (_, _) => Ubah();
        _alamat.TextChanged += (_, _) => Ubah();
        _jenis.SelectedIndexChanged += (_, _) => Ubah();
        _lat.ValueChanged += (_, _) => Ubah();
        _lon.ValueChanged += (_, _) => Ubah();
        foreach (var (_, angka) in _rentan) angka.ValueChanged += (_, _) => Ubah();
        _tombolCari.Click += (_, _) => MintaCari();
        _cari.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            MintaCari();
        };
        _hasil.SelectedIndexChanged += (_, _) => SaatHasilDipilih();

        Kosongkan(null);
    }

    // ---------------------------------------------------------------- API

    /// <summary>Mengosongkan form ke nilai awal lokasi baru, opsional dengan nama dan koordinat awal.</summary>
    public void Kosongkan(PraIsiLokasi? praIsi)
    {
        _mengisi = true;
        try
        {
            _nama.Text = praIsi is null ? "" : PembantuFormHalaman.Potong(praIsi.Nama.Trim(), NamaMaks);
            PembantuFormHalaman.Pilih(_jenis, JenisLokasi.Sekolah);
            _alamat.Text = "";
            _cari.Text = "";
            _hasil.Items.Clear();
            _lat.Value = praIsi is null ? LatAwal : Klem(praIsi.Koordinat.Lat, _lat);
            _lon.Value = praIsi is null ? LonAwal : Klem(praIsi.Koordinat.Lon, _lon);
            foreach (var (_, angka) in _rentan) angka.Value = 0;
        }
        finally
        {
            _mengisi = false;
        }
    }

    public void Tampilkan(Lokasi lokasi)
    {
        ArgumentNullException.ThrowIfNull(lokasi);
        _mengisi = true;
        try
        {
            _nama.Text = lokasi.Nama;
            PembantuFormHalaman.Pilih(_jenis, lokasi.Jenis);
            _alamat.Text = lokasi.Alamat ?? "";
            _cari.Text = "";
            _hasil.Items.Clear();
            _lat.Value = Klem(lokasi.Koordinat.Lat, _lat);
            _lon.Value = Klem(lokasi.Koordinat.Lon, _lon);
            foreach (var (kategori, angka) in _rentan)
                angka.Value = Math.Min(RentanMaks, lokasi.KelompokRentan.Where(k => k.Kategori == kategori).Sum(k => (decimal)k.Jumlah));
        }
        finally
        {
            _mengisi = false;
        }
    }

    /// <summary>
    /// Membangun lokasi dari isi form. Melempar ArgumentException (pesan Indonesia) jika tidak valid;
    /// pemanggil menampilkannya ke pengguna.
    /// </summary>
    public Lokasi Bangun(int id)
    {
        string nama = _nama.Text.Trim();
        if (nama.Length == 0) throw new ArgumentException($"Nama lokasi wajib diisi (1–{NamaMaks} karakter).");
        string alamat = _alamat.Text.Trim();
        var jenis = PembantuFormHalaman.Ambil(_jenis, JenisLokasi.Sekolah);
        var koordinat = new Koordinat((double)_lat.Value, (double)_lon.Value);
        var lokasi = Lokasi.Buat(jenis, id, nama, koordinat, alamat.Length == 0 ? null : alamat);
        lokasi.AturKelompokRentan(_rentan
            .Where(r => r.Angka.Value > 0)
            .Select(r => new KelompokRentan(r.Kategori, (int)r.Angka.Value)));
        return lokasi;
    }

    /// <summary>Mode baca saja (Petugas): semua isian tidak dapat diubah dan pencarian disembunyikan.</summary>
    public void AturBisaUbah(bool bisa)
    {
        _bisaUbah = bisa;
        _nama.ReadOnly = !bisa;
        _alamat.ReadOnly = !bisa;
        _jenis.Enabled = bisa;
        _lat.Enabled = bisa;
        _lon.Enabled = bisa;
        foreach (var (_, angka) in _rentan) angka.Enabled = bisa;
        foreach (var kontrol in _kontrolCari) kontrol.Visible = bisa;
    }

    public void TampilkanHasilCari(IReadOnlyList<HasilGeocoding> hasil)
    {
        ArgumentNullException.ThrowIfNull(hasil);
        _mengisi = true;
        try
        {
            _hasil.BeginUpdate();
            _hasil.Items.Clear();
            foreach (var h in hasil) _hasil.Items.Add(h);
            _hasil.ClearSelected();
            _hasil.EndUpdate();
        }
        finally
        {
            _mengisi = false;
        }
    }

    public void FokusNama()
    {
        if (!_bisaUbah) return;
        _nama.Focus();
        _nama.SelectAll();
    }

    // ---------------------------------------------------------------- internal

    private void Ubah()
    {
        if (!_mengisi) Berubah?.Invoke(this, EventArgs.Empty);
    }

    private void MintaCari()
    {
        if (_bisaUbah) CariDiminta?.Invoke(this, _cari.Text.Trim());
    }

    private void SaatHasilDipilih()
    {
        if (_mengisi || !_bisaUbah || _hasil.SelectedItem is not HasilGeocoding h) return;
        _lat.Value = Klem(h.Koordinat.Lat, _lat);
        _lon.Value = Klem(h.Koordinat.Lon, _lon);
        if (string.IsNullOrWhiteSpace(_nama.Text)) _nama.Text = PembantuFormHalaman.Potong(h.Nama.Trim(), NamaMaks);
        Ubah();
    }

    private static string FormatHasil(HasilGeocoding h)
    {
        var bagian = new List<string> { h.Nama };
        if (!string.IsNullOrWhiteSpace(h.Wilayah)) bagian.Add(h.Wilayah);
        if (!string.IsNullOrWhiteSpace(h.Negara)) bagian.Add(h.Negara);
        return string.Join(", ", bagian);
    }

    private static decimal Klem(double nilai, NumericUpDown angka) =>
        Math.Min(angka.Maximum, Math.Max(angka.Minimum, Math.Round((decimal)nilai, 6)));

    /// <summary>Menambah baris [label][kontrol]; mengembalikan label-nya agar bisa ikut disembunyikan bersama kontrolnya.</summary>
    private static Label TambahBaris(TableLayoutPanel tata, string teks, Control kontrol, bool sejajarAtas = false)
    {
        int baris = tata.RowCount++;
        tata.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var label = Tema.BuatLabel(teks);
        label.Margin = new Padding(3, sejajarAtas ? 10 : 0, 12, 0);
        label.Anchor = sejajarAtas ? AnchorStyles.Top | AnchorStyles.Left : AnchorStyles.Left;
        tata.Controls.Add(label, 0, baris);
        tata.Controls.Add(kontrol, 1, baris);
        return label;
    }
}
