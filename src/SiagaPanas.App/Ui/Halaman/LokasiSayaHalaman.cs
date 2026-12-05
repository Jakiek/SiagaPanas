using System.ComponentModel;
using SiagaPanas.App.Ui.Kontrol;
using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Model;
using SiagaPanas.Data;

namespace SiagaPanas.App.Ui.Halaman;

/// <summary>
/// H2 Lokasi Saya: daftar lokasi di kiri, form detail di kanan (docs/desain-ui.md).
/// Admin dapat menambah/mengubah/menghapus; Petugas hanya melihat.
/// </summary>
public sealed class LokasiSayaHalaman : HalamanBasis
{
    private readonly DataGridView _grid = new();
    private readonly PanelFormLokasi _form = new();
    private readonly TombolSekunder _tombolBaru = new() { Text = "Baru" };
    private readonly TombolPrimer _tombolSimpan = new() { Text = "Simpan" };
    private readonly TombolSekunder _tombolHapus = new() { Text = "Hapus" };
    private readonly Label _labelLihat = Tema.BuatLabel("Mode lihat saja: hanya Admin yang dapat mengubah lokasi.", sekunder: true);

    private List<Lokasi> _daftar = [];
    private Lokasi? _aktif;          // lokasi tersimpan yang sedang ditampilkan; null = form lokasi baru
    private PraIsiLokasi? _praIsi;
    private bool _kotor;
    private bool _mengisi;           // true saat grid/form diisi lewat kode (abaikan event)
    private bool _bisaUbah;

    public LokasiSayaHalaman(KonteksAplikasi konteks) : base(konteks)
    {
        Tema.GayakanGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.Margin = Padding.Empty;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nama", FillWeight = 42, SortMode = DataGridViewColumnSortMode.NotSortable });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Jenis", FillWeight = 33, SortMode = DataGridViewColumnSortMode.NotSortable });
        var kolomRentan = new DataGridViewTextBoxColumn { HeaderText = "Rentan (orang)", FillWeight = 25, SortMode = DataGridViewColumnSortMode.NotSortable };
        kolomRentan.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        kolomRentan.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        _grid.Columns.Add(kolomRentan);

        var kartuDaftar = new Kartu { Judul = "Daftar lokasi", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0) };
        kartuDaftar.Isi.Controls.Add(_grid);

        _labelLihat.Anchor = AnchorStyles.Left;
        _labelLihat.Margin = new Padding(8, 0, 0, 0);
        var tombol = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
            Padding = new Padding(0, 8, 0, 0),
        };
        tombol.Controls.Add(_tombolBaru);
        tombol.Controls.Add(_tombolSimpan);
        tombol.Controls.Add(_tombolHapus);
        tombol.Controls.Add(_labelLihat);

        var isiForm = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
        };
        isiForm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        isiForm.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        isiForm.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        isiForm.Controls.Add(_form, 0, 0);
        isiForm.Controls.Add(tombol, 0, 1);

        var kartuForm = new Kartu { Judul = "Detail lokasi", Dock = DockStyle.Fill, Margin = new Padding(8, 0, 0, 0) };
        kartuForm.Isi.Controls.Add(isiForm);

        var akar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
        };
        akar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        akar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        akar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        akar.Controls.Add(kartuDaftar, 0, 0);
        akar.Controls.Add(kartuForm, 1, 0);
        Badan.Controls.Add(akar);

        _grid.SelectionChanged += (_, _) => Aman(SaatBarisDipilih);
        _form.Berubah += (_, _) =>
        {
            if (_bisaUbah) _kotor = true;
        };
        _form.CariDiminta += async (_, kueri) => await JalankanAmanAsync(() => CariAsync(kueri), "Pencarian tempat gagal.");
        _tombolBaru.Click += (_, _) => Aman(SaatBaruDiklik);
        _tombolSimpan.Click += async (_, _) => await JalankanAmanAsync(SimpanAsync, "Gagal menyimpan lokasi.");
        _tombolHapus.Click += async (_, _) =>
        {
            if (KonfirmasiHapus()) await JalankanAmanAsync(HapusAsync, "Gagal menghapus lokasi.");
        };

        PerbaruiTombol();
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override string Judul => "Lokasi Saya";

    public override bool PunyaPerubahanBelumDisimpan => _bisaUbah && _kotor;

    public override void TerimaParameter(object parameter)
    {
        _praIsi = parameter switch
        {
            PraIsiLokasi pra => pra,
            KotaReferensi kota => new PraIsiLokasi(kota.Nama, kota.Koordinat),
            _ => null,
        };
    }

    public override async Task MuatAsync()
    {
        _bisaUbah = Konteks.PenggunaAktif?.BolehMengubahLokasi() == true;
        _form.AturBisaUbah(_bisaUbah);
        _tombolBaru.Visible = _bisaUbah;
        _tombolSimpan.Visible = _bisaUbah;
        _tombolHapus.Visible = _bisaUbah;
        _labelLihat.Visible = !_bisaUbah;

        var pra = _praIsi;
        _praIsi = null;
        await MuatDaftarAsync(_aktif?.Id);
        if (pra is null) return;
        if (_bisaUbah) MulaiBaru(pra);
        else TampilkanPeringatan("Hanya Admin yang dapat menambah lokasi.");
    }

    // ---------------------------------------------------------------- data

    /// <summary>Memuat ulang daftar dari database lalu menampilkan lokasi <paramref name="pilihId"/> (atau yang pertama; form baru jika kosong).</summary>
    private async Task MuatDaftarAsync(int? pilihId)
    {
        var semua = await Konteks.Db.Lokasi.SemuaAsync();
        if (IsDisposed) return;
        _daftar = semua.OrderBy(l => l.Nama, StringComparer.CurrentCultureIgnoreCase).ToList();
        IsiGrid();
        var target = _daftar.FirstOrDefault(l => l.Id == pilihId) ?? _daftar.FirstOrDefault();
        if (target is null) MulaiBaru(null);
        else Tampilkan(target);
    }

    private async Task SimpanAsync()
    {
        if (!_bisaUbah) return;
        Lokasi lokasi;
        try
        {
            lokasi = _form.Bangun(_aktif?.Id ?? 0);
        }
        catch (ArgumentException ex)
        {
            TampilkanPeringatan(PembantuFormHalaman.Pesan(ex));
            return;
        }

        int id;
        bool baru = _aktif is null;
        try
        {
            id = await Konteks.Db.Lokasi.SimpanAsync(lokasi);
        }
        catch (GalatDataException ex)
        {
            PencatatGalat.Catat("Simpan lokasi", ex);
            TampilkanGalat(ex.Message);
            return;
        }

        _kotor = false;
        await MuatDaftarAsync(id);
        TampilkanInfo(baru ? "Lokasi ditambahkan." : "Perubahan lokasi disimpan.");
    }

    private bool KonfirmasiHapus()
    {
        if (!_bisaUbah || _aktif is null) return false;
        var jawab = MessageBox.Show(this,
            $"Hapus lokasi {_aktif.Nama} beserta kegiatan, insiden, dan data cuacanya?\nTindakan ini tidak dapat dibatalkan.",
            "Hapus lokasi", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        return jawab == DialogResult.Yes;
    }

    private async Task HapusAsync()
    {
        if (_aktif is null) return;
        string nama = _aktif.Nama;
        try
        {
            await Konteks.Db.Lokasi.HapusAsync(_aktif.Id);
        }
        catch (DataTidakDitemukanException)
        {
            // sudah terhapus di tempat lain; cukup muat ulang
        }
        catch (GalatDataException ex)
        {
            PencatatGalat.Catat("Hapus lokasi", ex);
            TampilkanGalat(ex.Message);
            return;
        }

        _kotor = false;
        _aktif = null;
        await MuatDaftarAsync(null);
        TampilkanInfo($"Lokasi {nama} dihapus.");
    }

    private async Task CariAsync(string kueri)
    {
        if (kueri.Length is < 2 or > 100)
        {
            TampilkanPeringatan("Ketik nama tempat 2–100 karakter, lalu tekan Cari.");
            return;
        }
        var hasil = await Konteks.Geocoder.CariAsync(kueri);
        if (IsDisposed) return;
        _form.TampilkanHasilCari(hasil);
        TampilkanInfo(hasil.Count == 0
            ? "Tempat tidak ditemukan. Coba nama lain."
            : $"{hasil.Count} hasil. Klik salah satu untuk mengisi koordinat.");
    }

    // ---------------------------------------------------------------- grid dan form

    private void IsiGrid()
    {
        _mengisi = true;
        try
        {
            _grid.Rows.Clear();
            foreach (var l in _daftar)
            {
                int i = _grid.Rows.Add(l.Nama, Tema.NamaJenisLokasi(l.Jenis),
                    l.KelompokRentan.Sum(k => k.Jumlah).ToString("N0", Tema.Budaya));
                _grid.Rows[i].Tag = l;
            }
            _grid.ClearSelection();
        }
        finally
        {
            _mengisi = false;
        }
    }

    private void PilihBaris(int? lokasiId)
    {
        _mengisi = true;
        try
        {
            _grid.ClearSelection();
            if (lokasiId is null) return;
            foreach (DataGridViewRow baris in _grid.Rows)
            {
                if (baris.Tag is not Lokasi l || l.Id != lokasiId) continue;
                baris.Selected = true;
                if (baris.Cells.Count > 0) _grid.CurrentCell = baris.Cells[0];
                break;
            }
        }
        finally
        {
            _mengisi = false;
        }
    }

    private void Tampilkan(Lokasi lokasi)
    {
        _aktif = lokasi;
        _form.Tampilkan(lokasi);
        PilihBaris(lokasi.Id);
        _kotor = false;
        PerbaruiTombol();
    }

    private void MulaiBaru(PraIsiLokasi? pra)
    {
        _aktif = null;
        PilihBaris(null);
        _form.Kosongkan(pra);
        _kotor = pra is not null; // data prapengisian belum tersimpan
        PerbaruiTombol();
    }

    private void SaatBarisDipilih()
    {
        if (_mengisi || _grid.SelectedRows.Count == 0) return;
        if (_grid.SelectedRows[0].Tag is not Lokasi target) return;
        if (_aktif is not null && _aktif.Id == target.Id) return;
        if (!KonfirmasiBuang())
        {
            PilihBaris(_aktif?.Id);
            return;
        }
        Tampilkan(target);
    }

    private void SaatBaruDiklik()
    {
        if (!_bisaUbah || !KonfirmasiBuang()) return;
        MulaiBaru(null);
        _form.FokusNama();
    }

    /// <summary>True jika tidak ada perubahan, atau pengguna setuju membuangnya.</summary>
    private bool KonfirmasiBuang()
    {
        if (!PunyaPerubahanBelumDisimpan) return true;
        var jawab = MessageBox.Show(this, "Ada perubahan yang belum disimpan. Buang perubahan?", "Perubahan belum disimpan",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        return jawab == DialogResult.Yes;
    }

    private void PerbaruiTombol()
    {
        _tombolHapus.Enabled = _bisaUbah && _aktif is not null;
        _tombolSimpan.Enabled = _bisaUbah;
        _tombolBaru.Enabled = _bisaUbah;
    }

    /// <summary>Menjalankan handler sinkron di event UI tanpa pernah melempar (galat dicatat dan ditampilkan).</summary>
    private void Aman(Action aksi)
    {
        try
        {
            aksi();
        }
        catch (Exception ex)
        {
            PencatatGalat.Catat("Galat di halaman Lokasi Saya", ex);
            TampilkanGalat("Terjadi kesalahan pada halaman. Rincian dicatat di data/galat.log.");
        }
    }
}
