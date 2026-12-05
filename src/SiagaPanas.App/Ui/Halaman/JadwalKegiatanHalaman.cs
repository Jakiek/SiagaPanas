using System.ComponentModel;
using SiagaPanas.App.Ui.Kontrol;
using SiagaPanas.Core;
using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Model;
using SiagaPanas.Core.Penilaian;
using SiagaPanas.Data;

namespace SiagaPanas.App.Ui.Halaman;

/// <summary>
/// H3 Jadwal Kegiatan (docs/desain-ui.md): daftar kegiatan 7 hari ke depan, form kegiatan, cek bentrok otomatis
/// (heat index untuk kegiatan umum, WBGT untuk olahraga), dan "Sarankan jam aman".
/// Prakiraan cuaca lokasi diambil sekali per pemuatan lalu dipakai untuk semua kegiatan (hemat request).
/// </summary>
public sealed class JadwalKegiatanHalaman : HalamanBasis
{
    private const int HariPrakiraan = 8; // 7 hari pencarian jam aman + hari ini

    private readonly PemilihLokasi _pemilih = new() { Width = 320 };
    private readonly TombolSekunder _tombolSegarkan = new() { Text = "Segarkan" };
    private readonly Label _labelSumber = Tema.BuatLabel("", sekunder: true);

    private readonly DataGridView _grid = new();
    private readonly PanelFormKegiatan _form = new();
    private readonly TombolSekunder _tombolBaru = new() { Text = "Baru" };
    private readonly TombolPrimer _tombolSimpan = new() { Text = "Simpan & cek" };
    private readonly TombolSekunder _tombolHapus = new() { Text = "Hapus" };
    private readonly TombolSekunder _tombolBatalkan = new() { Text = "Batalkan kegiatan" };
    private readonly TombolPrimer _tombolSaran = new() { Text = "Sarankan jam aman" };

    // panel hasil
    private readonly Label _hasilMetode = Tema.BuatLabel("Simpan kegiatan untuk melihat penilaian risiko.", sekunder: true);
    private readonly LencanaLevel _hasilLevel = new() { Visible = false };
    private readonly Label _hasilAksi = Tema.BuatLabel("");
    private readonly Label _hasilData = Tema.BuatLabel("");
    private readonly ListBox _hasilJam = new() { Dock = DockStyle.Fill, IntegralHeight = false, Font = Tema.Dasar, BorderStyle = BorderStyle.FixedSingle };
    private readonly Label _labelSaran = Tema.BuatLabel("");
    private readonly TombolPrimer _tombolPindahkan = new() { Text = "Pindahkan ke jam ini", Visible = false };

    private Lokasi? _lokasi;
    private List<Kegiatan> _daftar = [];
    private readonly Dictionary<int, HasilCekKegiatan> _hasilPerKegiatan = [];
    private IReadOnlyList<PembacaanCuaca> _perJam = [];
    private Kegiatan? _aktif;
    private DateTime? _saran;
    private int? _pilihKegiatanId;
    private bool _kotor;
    private bool _mengisi;

    public JadwalKegiatanHalaman(KonteksAplikasi konteks) : base(konteks)
    {
        // --- bilah atas
        var atas = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true,
            BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, 8),
        };
        var labelLokasi = Tema.BuatLabel("Lokasi:", tebal: true);
        labelLokasi.Anchor = AnchorStyles.Left;
        labelLokasi.Margin = new Padding(0, 8, 6, 0);
        _labelSumber.Margin = new Padding(12, 8, 0, 0);
        atas.Controls.AddRange([labelLokasi, _pemilih, _tombolSegarkan, _labelSumber]);

        // --- daftar kegiatan
        Tema.GayakanGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Kegiatan", FillWeight = 34, SortMode = DataGridViewColumnSortMode.NotSortable });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Waktu", FillWeight = 30, SortMode = DataGridViewColumnSortMode.NotSortable });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", FillWeight = 14, SortMode = DataGridViewColumnSortMode.NotSortable });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Risiko", FillWeight = 22, SortMode = DataGridViewColumnSortMode.NotSortable });
        var kartuDaftar = new Kartu { Judul = "Kegiatan 7 hari ke depan", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0) };
        kartuDaftar.Isi.Controls.Add(_grid);

        // --- form + tombol
        var tombol = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true,
            BackColor = Color.Transparent, Margin = Padding.Empty, Padding = new Padding(0, 6, 0, 0),
        };
        tombol.Controls.AddRange([_tombolBaru, _tombolSimpan, _tombolHapus, _tombolBatalkan, _tombolSaran]);

        // --- hasil penilaian
        var barisLevel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true,
            BackColor = Color.Transparent, Margin = Padding.Empty,
        };
        _hasilMetode.Margin = new Padding(0, 4, 8, 0);
        _hasilLevel.Margin = new Padding(0, 2, 0, 0);
        barisLevel.Controls.AddRange([_hasilMetode, _hasilLevel]);
        _hasilData.ForeColor = Tema.WarnaLevel(LevelRisiko.SangatWaspada);

        var barisSaran = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true,
            BackColor = Color.Transparent, Margin = Padding.Empty,
        };
        _labelSaran.Margin = new Padding(0, 8, 8, 0);
        barisSaran.Controls.AddRange([_labelSaran, _tombolPindahkan]);

        var tataHasil = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, BackColor = Color.Transparent, Margin = Padding.Empty };
        tataHasil.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tataHasil.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tataHasil.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tataHasil.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tataHasil.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tataHasil.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tataHasil.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tataHasil.Controls.Add(barisLevel, 0, 0);
        tataHasil.Controls.Add(_hasilAksi, 0, 1);
        tataHasil.Controls.Add(_hasilData, 0, 2);
        tataHasil.Controls.Add(Tema.BuatLabel("Jam bermasalah:", sekunder: true), 0, 3);
        tataHasil.Controls.Add(_hasilJam, 0, 4);
        tataHasil.Controls.Add(barisSaran, 0, 5);
        var kartuHasil = new Kartu { Judul = "Hasil penilaian risiko", Dock = DockStyle.Fill, Margin = new Padding(0, 8, 0, 0) };
        kartuHasil.Isi.Controls.Add(tataHasil);

        // Tinggi kartu memakai persen (bukan AutoSize): Kartu berisi panel Dock=Fill sehingga AutoSize tidak andal.
        var kanan = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent, Margin = new Padding(8, 0, 0, 0) };
        kanan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kanan.RowStyles.Add(new RowStyle(SizeType.Percent, 57));
        kanan.RowStyles.Add(new RowStyle(SizeType.Percent, 43));
        var kartuForm = new Kartu { Judul = "Detail kegiatan", Dock = DockStyle.Fill, Margin = Padding.Empty };
        var isiForm = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent, Margin = Padding.Empty, AutoScroll = true };
        isiForm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        isiForm.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        isiForm.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        isiForm.Controls.Add(_form, 0, 0);
        isiForm.Controls.Add(tombol, 0, 1);
        _form.Dock = DockStyle.Top;
        kartuForm.Isi.Controls.Add(isiForm);
        kanan.Controls.Add(kartuForm, 0, 0);
        kanan.Controls.Add(kartuHasil, 0, 1);

        var tengah = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent, Margin = Padding.Empty };
        tengah.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        tengah.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        tengah.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tengah.Controls.Add(kartuDaftar, 0, 0);
        tengah.Controls.Add(kanan, 1, 0);

        var akar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent, Margin = Padding.Empty };
        akar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        akar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        akar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        akar.Controls.Add(atas, 0, 0);
        akar.Controls.Add(tengah, 0, 1);
        Badan.Controls.Add(akar);

        // --- event
        _pemilih.LokasiBerubah += async (_, _) =>
        {
            if (_mengisi) return;
            await JalankanAmanAsync(() => GantiLokasiAsync(_pemilih.LokasiTerpilih, null), "Gagal memuat jadwal lokasi.");
        };
        _tombolSegarkan.Click += async (_, _) => await JalankanAmanAsync(() => MuatJadwalAsync(_aktif?.Id), "Gagal memuat jadwal.");
        _grid.SelectionChanged += (_, _) => { if (!_mengisi) SaatBarisDipilih(); };
        _form.Berubah += (_, _) => { if (!_mengisi) _kotor = true; };
        _tombolBaru.Click += (_, _) => { if (BolehBuang()) MulaiBaru(); };
        _tombolSimpan.Click += async (_, _) => await JalankanAmanAsync(SimpanAsync, "Gagal menyimpan kegiatan.");
        _tombolHapus.Click += async (_, _) => await JalankanAmanAsync(HapusAsync, "Gagal menghapus kegiatan.");
        _tombolBatalkan.Click += async (_, _) => await JalankanAmanAsync(BatalkanAsync, "Gagal membatalkan kegiatan.");
        _tombolSaran.Click += async (_, _) => await JalankanAmanAsync(SarankanAsync, "Gagal mencari jam aman.");
        _tombolPindahkan.Click += async (_, _) => await JalankanAmanAsync(PindahkanAsync, "Gagal memindahkan kegiatan.");

        PerbaruiTombol();
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override string Judul => "Jadwal Kegiatan";

    public override bool PunyaPerubahanBelumDisimpan => _kotor;

    /// <summary>Parameter <see cref="int"/> = id kegiatan yang langsung dipilih (dari Dashboard).</summary>
    public override void TerimaParameter(object parameter)
    {
        if (parameter is int id) _pilihKegiatanId = id;
    }

    public override async Task MuatAsync()
    {
        _mengisi = true;
        try
        {
            await _pemilih.MuatAsync(Konteks.Db.Lokasi);
        }
        finally
        {
            _mengisi = false;
        }

        if (_pilihKegiatanId is int id)
        {
            _pilihKegiatanId = null;
            var k = await Konteks.Db.Kegiatan.AmbilAsync(id);
            if (k is not null)
            {
                _mengisi = true;
                try { _pemilih.Pilih(k.LokasiId); } finally { _mengisi = false; }
                await GantiLokasiAsync(_pemilih.LokasiTerpilih, k.Id);
                return;
            }
        }
        await GantiLokasiAsync(_pemilih.LokasiTerpilih, _aktif?.Id);
    }

    // ------------------------------------------------------------------ data

    private async Task GantiLokasiAsync(Lokasi? lokasi, int? pilihId)
    {
        if (lokasi is null)
        {
            _lokasi = null;
            _daftar = [];
            _perJam = [];
            IsiGrid();
            MulaiBaru();
            _labelSumber.Text = "Belum ada lokasi. Tambahkan lokasi di halaman Lokasi Saya.";
            PerbaruiTombol();
            return;
        }
        _lokasi = lokasi;
        await MuatJadwalAsync(pilihId);
    }

    /// <summary>Memuat kegiatan lokasi (hari ini s.d. 7 hari ke depan), prakiraan cuaca sekali, lalu menilai semuanya.</summary>
    private async Task MuatJadwalAsync(int? pilihId)
    {
        if (_lokasi is null) return;
        var sekarang = WaktuWib.Sekarang();
        var dari = sekarang.Date;
        var sampai = dari.AddDays(HariPrakiraan);

        var daftar = await Konteks.Db.Kegiatan.PerLokasiAsync(_lokasi.Id, dari, sampai);
        _daftar = daftar.OrderBy(k => k.Mulai).ToList();

        _perJam = [];
        _hasilPerKegiatan.Clear();
        try
        {
            var prakiraan = await Konteks.Cuaca.PrakiraanPerJamAsync(_lokasi.Koordinat, HariPrakiraan);
            _perJam = prakiraan.PerJam;
            _labelSumber.Text = prakiraan.Sumber switch
            {
                SumberData.Cache => $"Data terakhir: {prakiraan.DiambilPada.ToOffset(TimeSpan.FromHours(7)):dd MMM HH:mm} WIB (offline)",
                SumberData.DataContoh => "Data contoh (mode demo)",
                _ => $"Prakiraan Open-Meteo, diambil {prakiraan.DiambilPada.ToOffset(TimeSpan.FromHours(7)):HH:mm} WIB",
            };
        }
        catch (GalatCuacaException ex)
        {
            _labelSumber.Text = ex.Message;
            TampilkanPeringatan("Prakiraan cuaca tidak tersedia; kegiatan tidak bisa dinilai.");
        }

        var perencana = new PerencanaKegiatan(Konteks.Penilai);
        foreach (var k in _daftar)
            _hasilPerKegiatan[k.Id] = perencana.CekBentrok(k, _lokasi, _perJam);

        if (IsDisposed) return;
        IsiGrid();
        var target = _daftar.FirstOrDefault(k => k.Id == pilihId);
        if (target is not null) PilihBaris(target.Id);
        else if (_aktif is null || _daftar.All(k => k.Id != _aktif.Id)) MulaiBaru();
        PerbaruiTombol();
    }

    private async Task SimpanAsync()
    {
        if (_lokasi is null)
        {
            TampilkanPeringatan("Pilih lokasi dulu.");
            return;
        }

        Kegiatan kegiatan;
        try
        {
            kegiatan = _form.Bangun(_aktif?.Id ?? 0, _lokasi.Id, _aktif?.Status ?? StatusKegiatan.Terjadwal);
        }
        catch (ArgumentException ex)
        {
            TampilkanPeringatan(PembantuFormHalaman.Pesan(ex));
            return;
        }

        bool baru = kegiatan.Id == 0;
        int id;
        try
        {
            id = await Konteks.Db.Kegiatan.SimpanAsync(kegiatan);
        }
        catch (GalatDataException ex)
        {
            PencatatGalat.Catat("Simpan kegiatan", ex);
            TampilkanGalat(ex.Message);
            return;
        }

        _kotor = false;
        await MuatJadwalAsync(id);
        TampilkanInfo(baru ? "Kegiatan disimpan dan dinilai." : "Perubahan kegiatan disimpan dan dinilai ulang.");
    }

    private async Task HapusAsync()
    {
        if (_aktif is null) return;
        var jawab = MessageBox.Show(this, $"Hapus kegiatan \"{_aktif.Nama}\"?", "Hapus kegiatan",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (jawab != DialogResult.Yes) return;

        try
        {
            await Konteks.Db.Kegiatan.HapusAsync(_aktif.Id);
        }
        catch (DataTidakDitemukanException)
        {
            // sudah terhapus di tempat lain
        }
        catch (GalatDataException ex)
        {
            TampilkanGalat(ex.Message);
            return;
        }
        _kotor = false;
        _aktif = null;
        await MuatJadwalAsync(null);
        TampilkanInfo("Kegiatan dihapus.");
    }

    private async Task BatalkanAsync()
    {
        if (_aktif is null || _aktif.Status == StatusKegiatan.Dibatalkan) return;
        var jawab = MessageBox.Show(this, $"Tandai kegiatan \"{_aktif.Nama}\" sebagai dibatalkan?", "Batalkan kegiatan",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (jawab != DialogResult.Yes) return;

        await Konteks.Db.Kegiatan.UbahStatusAsync(_aktif.Id, StatusKegiatan.Dibatalkan);
        _kotor = false;
        await MuatJadwalAsync(_aktif.Id);
        TampilkanInfo("Kegiatan dibatalkan (tercatat di laporan bulanan).");
    }

    private Task SarankanAsync()
    {
        _saran = null;
        _tombolPindahkan.Visible = false;
        if (_aktif is null || _lokasi is null)
        {
            TampilkanPeringatan("Simpan kegiatan dulu, lalu klik Sarankan jam aman.");
            return Task.CompletedTask;
        }
        if (!_aktif.LuarRuang)
        {
            _labelSaran.Text = "Kegiatan dalam ruang tidak memerlukan jam aman.";
            return Task.CompletedTask;
        }
        if (_perJam.Count == 0)
        {
            _labelSaran.Text = "Prakiraan cuaca belum tersedia, jam aman tidak bisa dicari.";
            return Task.CompletedTask;
        }

        var perencana = new PerencanaKegiatan(Konteks.Penilai);
        var mulaiCari = WaktuWib.Sekarang();
        var jam = perencana.SarankanJamAman(_aktif, _lokasi, _perJam, mulaiCari);
        if (jam is DateTime j)
        {
            _saran = j;
            var durasi = _aktif.Selesai - _aktif.Mulai;
            _labelSaran.Text = $"Jam aman terdekat: {PembantuFormHalaman.Rentang(j, j + durasi, denganHari: true)} WIB.";
            _labelSaran.ForeColor = Tema.WarnaLevel(LevelRisiko.Aman);
            _tombolPindahkan.Visible = _aktif.Status != StatusKegiatan.Dibatalkan && j != _aktif.Mulai;
        }
        else
        {
            _labelSaran.Text = "Tidak ada jam aman dalam 7 hari. Pertimbangkan memindahkan kegiatan ke dalam ruang.";
            _labelSaran.ForeColor = Tema.WarnaLevel(LevelRisiko.Bahaya);
        }
        return Task.CompletedTask;
    }

    private async Task PindahkanAsync()
    {
        if (_aktif is null || _saran is not DateTime jam) return;
        var durasi = _aktif.Selesai - _aktif.Mulai;
        _aktif.AturWaktu(jam, jam + durasi);
        _aktif.Status = StatusKegiatan.Dipindah;
        await Konteks.Db.Kegiatan.SimpanAsync(_aktif);
        _kotor = false;
        _saran = null;
        _tombolPindahkan.Visible = false;
        await MuatJadwalAsync(_aktif.Id);
        TampilkanInfo($"Kegiatan dipindah ke {jam:dddd, dd MMM HH:mm}.");
    }

    // ------------------------------------------------------------------ tampilan

    private void IsiGrid()
    {
        _mengisi = true;
        try
        {
            _grid.Rows.Clear();
            foreach (var k in _daftar)
            {
                string risiko;
                Color? warna = null;
                if (!k.LuarRuang) risiko = "Dalam ruang";
                else if (_hasilPerKegiatan.TryGetValue(k.Id, out var h))
                {
                    if (!h.DataLengkap && h.SemuaJam.Count == 0) risiko = "Data belum ada";
                    else
                    {
                        risiko = $"{PembantuFormHalaman.NamaMetode(h.Metode)}: {Tema.NamaLevel(h.LevelTertinggi)}" +
                                 (h.DataLengkap ? "" : " (data belum lengkap)");
                        warna = Tema.WarnaLevel(h.LevelTertinggi);
                    }
                }
                else risiko = "-";

                int i = _grid.Rows.Add(k.Nama, PembantuFormHalaman.Rentang(k.Mulai, k.Selesai, denganHari: true),
                    PembantuFormHalaman.NamaStatus(k.Status), risiko);
                var baris = _grid.Rows[i];
                baris.Tag = k.Id;
                if (warna is Color w)
                {
                    var sel = baris.Cells[3];
                    sel.Style.BackColor = w;
                    sel.Style.ForeColor = Tema.TeksKontras(w);
                    sel.Style.SelectionBackColor = w;
                    sel.Style.SelectionForeColor = Tema.TeksKontras(w);
                }
                if (k.Status == StatusKegiatan.Dibatalkan)
                    baris.DefaultCellStyle.ForeColor = Tema.TeksSekunder;
            }
            _grid.ClearSelection();
        }
        finally
        {
            _mengisi = false;
        }
    }

    private void PilihBaris(int kegiatanId)
    {
        foreach (DataGridViewRow r in _grid.Rows)
        {
            if (r.Tag is int id && id == kegiatanId)
            {
                _mengisi = true;
                try
                {
                    _grid.ClearSelection();
                    r.Selected = true;
                    _grid.CurrentCell = r.Cells[0];
                }
                finally
                {
                    _mengisi = false;
                }
                Tampilkan(_daftar.First(k => k.Id == kegiatanId));
                return;
            }
        }
    }

    private void SaatBarisDipilih()
    {
        if (_grid.SelectedRows.Count == 0 || _grid.SelectedRows[0].Tag is not int id) return;
        if (_aktif?.Id == id) return;
        if (!BolehBuang())
        {
            if (_aktif is not null) PilihBaris(_aktif.Id);
            return;
        }
        var k = _daftar.FirstOrDefault(x => x.Id == id);
        if (k is not null) Tampilkan(k);
    }

    private bool BolehBuang()
    {
        if (!_kotor) return true;
        var jawab = MessageBox.Show(this, "Perubahan kegiatan belum disimpan. Buang perubahan?", "Perubahan belum disimpan",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (jawab != DialogResult.Yes) return false;
        _kotor = false;
        return true;
    }

    private void MulaiBaru()
    {
        _mengisi = true;
        try
        {
            _aktif = null;
            _form.Kosongkan(WaktuWib.Sekarang());
            _grid.ClearSelection();
        }
        finally
        {
            _mengisi = false;
        }
        _kotor = false;
        TampilkanHasil(null);
        _form.FokusNama();
        PerbaruiTombol();
    }

    private void Tampilkan(Kegiatan k)
    {
        _mengisi = true;
        try
        {
            _aktif = k;
            _form.Tampilkan(k);
        }
        finally
        {
            _mengisi = false;
        }
        _kotor = false;
        TampilkanHasil(_hasilPerKegiatan.TryGetValue(k.Id, out var h) ? h : null);
        PerbaruiTombol();
    }

    private void TampilkanHasil(HasilCekKegiatan? h)
    {
        _saran = null;
        _labelSaran.Text = "";
        _tombolPindahkan.Visible = false;
        _hasilJam.Items.Clear();
        _hasilAksi.Text = "";
        _hasilData.Text = "";

        if (_aktif is null)
        {
            _hasilMetode.Text = "Simpan kegiatan untuk melihat penilaian risiko.";
            _hasilLevel.Visible = false;
            return;
        }
        if (!_aktif.LuarRuang)
        {
            _hasilMetode.Text = "Kegiatan dalam ruang: tidak dinilai terhadap cuaca luar.";
            _hasilLevel.Visible = false;
            return;
        }
        if (h is null)
        {
            _hasilMetode.Text = "Belum dinilai (prakiraan cuaca tidak tersedia).";
            _hasilLevel.Visible = false;
            return;
        }

        _hasilMetode.Text = h.Metode == JenisMetode.Wbgt
            ? $"Metode: WBGT (olahraga, profil {PembantuFormHalaman.NamaProfil(_aktif.ProfilPeserta ?? ProfilPeserta.BelumTerlatih)}). Level tertinggi:"
            : "Metode: heat index (kegiatan umum). Level tertinggi:";
        _hasilLevel.Level = h.LevelTertinggi;
        _hasilLevel.Visible = h.SemuaJam.Count > 0;

        var aksi = h.SemuaJam.Where(p => p.LevelEfektif == h.LevelTertinggi && !string.IsNullOrEmpty(p.AksiSingkat))
            .Select(p => p.AksiSingkat).FirstOrDefault();
        _hasilAksi.Text = aksi is null
            ? (h.Bentrok ? "Kegiatan bentrok dengan jam berisiko. Gunakan \"Sarankan jam aman\"." : "Tidak bentrok: semua jam pada level Aman/Waspada.")
            : $"Aksi: {aksi}";
        _hasilAksi.ForeColor = h.Bentrok ? Tema.WarnaLevel(LevelRisiko.Bahaya) : Tema.TeksUtama;

        if (!h.DataLengkap)
            _hasilData.Text = $"Peringatan: {h.JamTanpaData} jam kegiatan belum punya data prakiraan, jadi hasil ini belum lengkap.";

        foreach (var p in h.JamBermasalah)
            _hasilJam.Items.Add($"{p.Waktu:ddd dd MMM HH:mm}  ·  {p.NilaiC:0.0} °C  ·  {Tema.NamaLevel(p.LevelEfektif)}" +
                                (string.IsNullOrEmpty(p.AksiSingkat) ? "" : $"  ·  {p.AksiSingkat}"));
        if (_hasilJam.Items.Count == 0) _hasilJam.Items.Add("Tidak ada jam bermasalah.");
    }

    private void PerbaruiTombol()
    {
        bool adaLokasi = _lokasi is not null;
        bool adaAktif = _aktif is not null;
        _tombolSimpan.Enabled = adaLokasi;
        _tombolBaru.Enabled = adaLokasi;
        _tombolHapus.Enabled = adaAktif;
        _tombolBatalkan.Enabled = adaAktif && _aktif!.Status != StatusKegiatan.Dibatalkan;
        _tombolSaran.Enabled = adaAktif;
    }
}
