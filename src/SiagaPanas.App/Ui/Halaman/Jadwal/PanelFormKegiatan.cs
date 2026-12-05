using SiagaPanas.Core;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Halaman;

/// <summary>
/// Form kegiatan (nama, tanggal, jam mulai, durasi, intensitas, luar ruang, olahraga + jenis/profil/jumlah peserta) untuk halaman Jadwal.
/// Hanya UI: tidak menyentuh database. Waktu dibangun sebagai WIB lokal (<see cref="DateTimeKind.Unspecified"/>), tidak pernah dari jam mesin.
/// </summary>
internal sealed class PanelFormKegiatan : TableLayoutPanel
{
    private const int NamaMaks = 100;
    private const decimal DurasiMin = 0.5m;
    private const decimal DurasiMaks = Kegiatan.DurasiMaksimalJam;
    private const decimal PesertaMaks = 100000m;
    // [placeholder: jam mulai awal kegiatan baru 08:00, durasi awal 2 jam]
    private static readonly TimeSpan JamAwal = TimeSpan.FromHours(8);
    private const decimal DurasiAwal = 2m;
    // Tanggal dasar untuk DateTimePicker jam (hanya jam:menit yang dipakai).
    private static readonly DateTime DasarJam = new(2000, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

    private readonly TextBox _nama = Tema.BuatKotakTeks();
    private readonly DateTimePicker _tanggal = BuatPemilihWaktu("dd MMM yyyy", false);
    private readonly DateTimePicker _jam = BuatPemilihWaktu("HH:mm", true);
    private readonly NumericUpDown _durasi = PembantuFormHalaman.BuatAngka(DurasiMin, DurasiMaks, 1, 0.5m);
    private readonly ComboBox _intensitas = PembantuFormHalaman.BuatCombo();
    private readonly CheckBox _luarRuang = new() { Text = "Kegiatan di luar ruang", AutoSize = true, Font = Tema.Dasar, Margin = new Padding(3, 6, 18, 6) };
    private readonly CheckBox _olahraga = new() { Text = "Kegiatan olahraga", AutoSize = true, Font = Tema.Dasar, Margin = new Padding(3, 6, 3, 6) };
    private readonly ComboBox _jenisOlahraga = PembantuFormHalaman.BuatCombo();
    private readonly ComboBox _profil = PembantuFormHalaman.BuatCombo();
    private readonly NumericUpDown _peserta = PembantuFormHalaman.BuatAngka(0m, PesertaMaks, 0, 1m);
    private readonly Label _status = Tema.BuatLabel("-", tebal: true);

    private bool _mengisi;

    /// <summary>Dipicu saat pengguna mengubah isi form (bukan saat diisi lewat kode).</summary>
    public event EventHandler? Berubah;

    public PanelFormKegiatan()
    {
        Dock = DockStyle.Fill;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        ColumnCount = 4;
        BackColor = Color.Transparent;
        Margin = Padding.Empty;
        Padding = new Padding(0, 0, 8, 0);
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        _nama.MaxLength = NamaMaks;
        PembantuFormHalaman.IsiCombo(_intensitas, Enum.GetValues<Intensitas>().Select(i => (i, PembantuFormHalaman.NamaIntensitas(i))));
        PembantuFormHalaman.IsiCombo(_jenisOlahraga, Enum.GetValues<JenisOlahraga>().Select(j => (j, PembantuFormHalaman.NamaJenisOlahraga(j))));
        PembantuFormHalaman.IsiCombo(_profil, Enum.GetValues<ProfilPeserta>().Select(p => (p, PembantuFormHalaman.NamaProfil(p))));
        PembantuFormHalaman.Pilih(_intensitas, Intensitas.Sedang);
        PembantuFormHalaman.Pilih(_profil, ProfilPeserta.BelumTerlatih);
        _status.Anchor = AnchorStyles.Left;
        _status.Margin = new Padding(3, 0, 3, 0);

        TambahBaris(0, "Nama", _nama, 3);
        TambahBaris(1, "Tanggal", _tanggal, 1, "Jam mulai", _jam);
        TambahBaris(2, "Durasi (jam)", _durasi, 1, "Intensitas", _intensitas);

        var centang = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
        };
        centang.Controls.Add(_luarRuang);
        centang.Controls.Add(_olahraga);
        RowCount = 6;
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(centang, 1, 3);
        SetColumnSpan(centang, 3);

        TambahBaris(4, "Jenis olahraga", _jenisOlahraga, 1, "Profil peserta", _profil);
        TambahBaris(5, "Jumlah peserta", _peserta, 1, "Status", _status);

        _nama.TextChanged += (_, _) => Ubah();
        _tanggal.ValueChanged += (_, _) => Ubah();
        _jam.ValueChanged += (_, _) => Ubah();
        _durasi.ValueChanged += (_, _) => Ubah();
        _intensitas.SelectedIndexChanged += (_, _) => Ubah();
        _luarRuang.CheckedChanged += (_, _) => Ubah();
        _olahraga.CheckedChanged += (_, _) =>
        {
            TerapkanOlahraga();
            Ubah();
        };
        _jenisOlahraga.SelectedIndexChanged += (_, _) => Ubah();
        _profil.SelectedIndexChanged += (_, _) => Ubah();
        _peserta.ValueChanged += (_, _) => Ubah();

        Kosongkan(WaktuWib.Sekarang());
    }

    // ---------------------------------------------------------------- API

    /// <summary>Mengosongkan form ke nilai awal kegiatan baru pada tanggal <paramref name="hariIni"/> (WIB).</summary>
    public void Kosongkan(DateTime hariIni)
    {
        _mengisi = true;
        try
        {
            _nama.Text = "";
            _tanggal.Value = hariIni.Date;
            _jam.Value = DasarJam + JamAwal;
            _durasi.Value = DurasiAwal;
            PembantuFormHalaman.Pilih(_intensitas, Intensitas.Sedang);
            _luarRuang.Checked = true;
            _olahraga.Checked = false;
            PembantuFormHalaman.Pilih(_jenisOlahraga, JenisOlahraga.Lari);
            PembantuFormHalaman.Pilih(_profil, ProfilPeserta.BelumTerlatih);
            _peserta.Value = 0;
            _status.Text = "Baru (belum disimpan)";
            TerapkanOlahraga();
        }
        finally
        {
            _mengisi = false;
        }
    }

    public void Tampilkan(Kegiatan kegiatan)
    {
        ArgumentNullException.ThrowIfNull(kegiatan);
        _mengisi = true;
        try
        {
            _nama.Text = kegiatan.Nama;
            _tanggal.Value = kegiatan.Mulai.Date;
            _jam.Value = DasarJam + kegiatan.Mulai.TimeOfDay;
            decimal jam = Math.Round((decimal)(kegiatan.Selesai - kegiatan.Mulai).TotalHours * 2m, MidpointRounding.AwayFromZero) / 2m;
            _durasi.Value = Math.Min(DurasiMaks, Math.Max(DurasiMin, jam));
            PembantuFormHalaman.Pilih(_intensitas, kegiatan.Intensitas);
            _luarRuang.Checked = kegiatan.LuarRuang;
            _olahraga.Checked = kegiatan.AdalahOlahraga;
            PembantuFormHalaman.Pilih(_jenisOlahraga, kegiatan.JenisOlahraga ?? JenisOlahraga.Lari);
            PembantuFormHalaman.Pilih(_profil, kegiatan.ProfilPeserta ?? ProfilPeserta.BelumTerlatih);
            _peserta.Value = Math.Min(PesertaMaks, kegiatan.JumlahPeserta ?? 0);
            _status.Text = PembantuFormHalaman.NamaStatus(kegiatan.Status);
            TerapkanOlahraga();
        }
        finally
        {
            _mengisi = false;
        }
    }

    /// <summary>
    /// Membangun kegiatan dari isi form. Melempar ArgumentException (pesan Indonesia) jika tidak valid.
    /// Jumlah peserta dipertahankan walau kegiatan bukan olahraga (kolom hanya dinonaktifkan).
    /// </summary>
    public Kegiatan Bangun(int id, int lokasiId, StatusKegiatan status)
    {
        string nama = _nama.Text.Trim();
        if (nama.Length == 0) throw new ArgumentException($"Nama kegiatan wajib diisi (1–{NamaMaks} karakter).");

        var jam = _jam.Value;
        var mulai = DateTime.SpecifyKind(_tanggal.Value.Date + new TimeSpan(jam.Hour, jam.Minute, 0), DateTimeKind.Unspecified);
        var selesai = mulai + TimeSpan.FromHours((double)_durasi.Value);

        bool olahraga = _olahraga.Checked;
        JenisOlahraga? jenis = olahraga ? PembantuFormHalaman.Ambil(_jenisOlahraga, JenisOlahraga.Lari) : null;
        ProfilPeserta? profil = olahraga ? PembantuFormHalaman.Ambil(_profil, ProfilPeserta.BelumTerlatih) : null;
        int? peserta = _peserta.Value >= 1 ? (int)_peserta.Value : null;

        return new Kegiatan(id, lokasiId, nama, mulai, selesai,
            PembantuFormHalaman.Ambil(_intensitas, Intensitas.Sedang), _luarRuang.Checked, jenis, profil, peserta, status);
    }

    public void FokusNama()
    {
        _nama.Focus();
        _nama.SelectAll();
    }

    // ---------------------------------------------------------------- internal

    private void Ubah()
    {
        if (!_mengisi) Berubah?.Invoke(this, EventArgs.Empty);
    }

    private void TerapkanOlahraga()
    {
        bool aktif = _olahraga.Checked;
        _jenisOlahraga.Enabled = aktif;
        _profil.Enabled = aktif;
        _peserta.Enabled = aktif;
    }

    private static DateTimePicker BuatPemilihWaktu(string format, bool naikTurun) => new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = format,
        ShowUpDown = naikTurun,
        Font = Tema.Dasar,
        Anchor = AnchorStyles.Left | AnchorStyles.Right,
        Margin = new Padding(3, 4, 3, 4),
    };

    /// <summary>Satu baris: [label][kontrol] dan, jika diberi, [label2][kontrol2]; <paramref name="rentang"/> = lebar kolom kontrol pertama.</summary>
    private void TambahBaris(int baris, string teks, Control kontrol, int rentang, string? teks2 = null, Control? kontrol2 = null)
    {
        if (RowStyles.Count <= baris) RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var label = Tema.BuatLabel(teks);
        label.Anchor = AnchorStyles.Left;
        label.Margin = new Padding(3, 0, 8, 0);
        Controls.Add(label, 0, baris);
        Controls.Add(kontrol, 1, baris);
        if (rentang > 1) SetColumnSpan(kontrol, rentang);
        if (teks2 is null || kontrol2 is null) return;
        var label2 = Tema.BuatLabel(teks2);
        label2.Anchor = AnchorStyles.Left;
        label2.Margin = new Padding(14, 0, 8, 0);
        Controls.Add(label2, 2, baris);
        Controls.Add(kontrol2, 3, baris);
    }
}
