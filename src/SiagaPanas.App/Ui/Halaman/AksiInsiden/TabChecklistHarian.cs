using SiagaPanas.App.Ui.Kontrol;
using SiagaPanas.Core;
using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Halaman.AksiInsiden;

/// <summary>
/// Tab "Checklist Harian": aksi sesuai jenis lokasi dan level pada tanggal terpilih. Level diambil dari prakiraan
/// (level efektif tertinggi hari itu), bisa diganti manual (mis. untuk tanggal lampau). Mencentang langsung tersimpan.
/// </summary>
public sealed class TabChecklistHarian : UserControl
{
    private const int KolomCentang = 0, KolomTeks = 1, KolomOleh = 2;

    private readonly KonteksTab _k;
    private readonly PemilihLokasi _lokasi = new() { Width = 260, Anchor = AnchorStyles.Left };
    private readonly DateTimePicker _tanggal = new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd/MM/yyyy", // numerik: nama hari/bulan DateTimePicker ikut bahasa Windows, bukan id-ID
        Font = Tema.Dasar,
        Width = 230,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(3, 4, 3, 4),
    };
    private readonly ComboBox _level = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Font = Tema.Dasar,
        Width = 150,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(3, 4, 3, 4),
    };
    private readonly LencanaLevel _lencana = new() { Anchor = AnchorStyles.Left };
    private readonly Label _petunjuk = Tema.BuatLabel("", sekunder: true);
    private readonly Label _info = Tema.BuatLabel("", sekunder: true);
    private readonly DataGridView _grid = new();

    private Dictionary<int, string?> _sumber = [];
    private (int LokasiId, IReadOnlyList<PenilaianRisiko> Penilaian)? _prakiraan;
    private bool _menyetel;
    private bool _tanggalSudahDiisi;

    public TabChecklistHarian(KonteksTab k)
    {
        ArgumentNullException.ThrowIfNull(k);
        _k = k;
        Dock = DockStyle.Fill;
        BackColor = Color.Transparent;

        for (int i = 0; i <= (int)LevelRisiko.BahayaEkstrem; i++) _level.Items.Add(Tema.NamaLevel((LevelRisiko)i));
        _level.SelectedIndex = 0;
        _lencana.Level = LevelRisiko.Aman;
        _petunjuk.Font = Tema.Kecil;
        _petunjuk.Anchor = AnchorStyles.Left;
        _petunjuk.MaximumSize = new Size(360, 0);
        _info.Margin = new Padding(3, 8, 3, 8);
        _info.Visible = false;

        BangunGrid();

        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
        };
        bar.Controls.Add(LabelBar("Lokasi"));
        bar.Controls.Add(_lokasi);
        bar.Controls.Add(LabelBar("Tanggal"));
        bar.Controls.Add(_tanggal);
        bar.Controls.Add(LabelBar("Level hari ini"));
        bar.Controls.Add(_level);
        bar.Controls.Add(_lencana);
        bar.Controls.Add(_petunjuk);

        var tata = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent, Margin = Padding.Empty };
        tata.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tata.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tata.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tata.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tata.Controls.Add(bar, 0, 0);
        tata.Controls.Add(_info, 0, 1);
        tata.Controls.Add(_grid, 0, 2);
        Controls.Add(tata);

        _lokasi.LokasiBerubah += async (_, _) =>
        {
            if (_menyetel) return;
            await _k.Jalankan(() => MuatChecklistAsync(hitungLevel: true), "Gagal memuat checklist.");
        };
        _tanggal.ValueChanged += async (_, _) =>
        {
            if (_menyetel) return;
            await _k.Jalankan(() => MuatChecklistAsync(hitungLevel: true), "Gagal memuat checklist.");
        };
        _level.SelectionChangeCommitted += async (_, _) =>
        {
            _petunjuk.Text = "Level diatur manual.";
            _lencana.Level = LevelTerpilih;
            await _k.Jalankan(() => MuatChecklistAsync(hitungLevel: false), "Gagal memuat checklist.");
        };
        _grid.CellContentClick += async (_, e) =>
        {
            if (e.ColumnIndex == KolomCentang && e.RowIndex >= 0)
                await _k.Jalankan(() => UbahCentangAsync(e.RowIndex), "Gagal menyimpan centang.");
        };
        _grid.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Space || _grid.CurrentRow is null) return;
            e.Handled = true;
            int indeks = _grid.CurrentRow.Index;
            await _k.Jalankan(() => UbahCentangAsync(indeks), "Gagal menyimpan centang.");
        };
    }

    private LevelRisiko LevelTerpilih => (LevelRisiko)Math.Max(0, _level.SelectedIndex);

    private static Label LabelBar(string teks)
    {
        var l = Tema.BuatLabel(teks, tebal: true);
        l.Anchor = AnchorStyles.Left;
        l.Margin = new Padding(8, 0, 2, 0);
        return l;
    }

    private void BangunGrid()
    {
        Tema.GayakanGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.Margin = new Padding(0, 6, 0, 0);
        _grid.RowTemplate.MinimumHeight = 30;
        _grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        _grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Selesai", FillWeight = 11, MinimumWidth = 70 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Aksi (arahkan kursor untuk melihat sumber)", FillWeight = 59 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Dicentang oleh / waktu", FillWeight = 30 });
    }

    /// <summary>Dipanggil saat tab ditampilkan: muat ulang lokasi, katalog (untuk sumber), lalu checklist.</summary>
    public async Task MuatAsync()
    {
        _prakiraan = null;
        _menyetel = true;
        try
        {
            if (!_tanggalSudahDiisi)
            {
                _tanggal.Value = WaktuWib.Sekarang().Date;
                _tanggalSudahDiisi = true;
            }
            await _lokasi.MuatAsync(_k.Konteks.Db.Lokasi);
            var katalog = await _k.Konteks.Db.Referensi.AksiRekomendasiAsync();
            _sumber = katalog.GroupBy(a => a.Id).ToDictionary(g => g.Key, g => g.First().Sumber);
        }
        finally
        {
            _menyetel = false;
        }
        await MuatChecklistAsync(hitungLevel: true);
    }

    private async Task MuatChecklistAsync(bool hitungLevel)
    {
        var lokasi = _lokasi.LokasiTerpilih;
        _grid.Rows.Clear();
        if (lokasi is null)
        {
            TampilkanInfo("Belum ada lokasi. Tambahkan lokasi di menu Lokasi Saya.");
            return;
        }

        var tanggal = DateOnly.FromDateTime(_tanggal.Value);
        if (hitungLevel) await HitungLevelAsync(lokasi, tanggal);

        var level = LevelTerpilih;
        var daftar = await _k.Konteks.Db.Checklist.HarianAsync(lokasi.Id, tanggal, level);
        if (IsDisposed) return;

        _grid.SuspendLayout();
        try
        {
            _grid.Rows.Clear();
            foreach (var item in daftar)
            {
                int indeks = _grid.Rows.Add(item.Selesai, item.Teks, RingkasCentang(item));
                var baris = _grid.Rows[indeks];
                baris.Tag = item.AksiId;
                string? sumber = _sumber.GetValueOrDefault(item.AksiId);
                baris.Cells[KolomTeks].ToolTipText = string.IsNullOrWhiteSpace(sumber) ? "Sumber tidak dicantumkan." : "Sumber: " + sumber;
                // Tanpa ini DataGridView menampilkan nilai mentah "True"/"False" sebagai tooltip sel centang.
                baris.Cells[KolomCentang].ToolTipText = "Centang jika aksi sudah dilakukan.";
            }
        }
        finally
        {
            _grid.ResumeLayout();
        }

        if (daftar.Count > 0) _info.Visible = false;
        else if (level == LevelRisiko.Aman) TampilkanInfo("Tidak ada aksi khusus untuk level Aman.");
        else TampilkanInfo($"Katalog belum memuat aksi untuk level {Tema.NamaLevel(level)} pada jenis lokasi ini.");
    }

    private async Task HitungLevelAsync(Lokasi lokasi, DateOnly tanggal)
    {
        IReadOnlyList<PenilaianRisiko>? penilaian = null;
        string? galat = null;
        if (_prakiraan is { } simpanan && simpanan.LokasiId == lokasi.Id)
        {
            penilaian = simpanan.Penilaian;
        }
        else
        {
            try
            {
                var hasil = await _k.Konteks.Risiko.PrakiraanRisikoAsync(lokasi);
                penilaian = hasil.Penilaian;
                _prakiraan = (lokasi.Id, penilaian);
            }
            catch (GalatCuacaException ex)
            {
                // Tanpa prakiraan, checklist tetap bisa dipakai dengan level manual.
                PencatatGalat.Catat("Gagal mengambil prakiraan untuk level checklist", ex);
                galat = ex.Message;
            }
        }

        var hariIni = penilaian?.Where(p => DateOnly.FromDateTime(p.Waktu) == tanggal).ToList();
        LevelRisiko level;
        if (hariIni is { Count: > 0 })
        {
            level = hariIni.Max(p => p.LevelEfektif);
            _petunjuk.Text = "Dihitung dari prakiraan (level efektif tertinggi hari itu). Bisa diganti manual.";
        }
        else
        {
            level = LevelRisiko.Aman;
            _petunjuk.Text = galat is null
                ? "Tidak ada prakiraan untuk tanggal ini; pilih level secara manual."
                : galat + " Pilih level secara manual.";
        }
        _level.SelectedIndex = (int)level;
        _lencana.Level = level;
    }

    private async Task UbahCentangAsync(int indeksBaris)
    {
        var lokasi = _lokasi.LokasiTerpilih;
        var pengguna = _k.Konteks.PenggunaAktif;
        if (lokasi is null || indeksBaris < 0 || indeksBaris >= _grid.Rows.Count) return;
        if (pengguna is null)
        {
            _k.Peringatan("Tidak ada pengguna yang masuk.");
            return;
        }

        var baris = _grid.Rows[indeksBaris];
        if (baris.Tag is not int aksiId) return;
        var tanggal = DateOnly.FromDateTime(_tanggal.Value);
        bool lama = baris.Cells[KolomCentang].Value is true;
        bool baru = !lama;

        baris.Cells[KolomCentang].Value = baru;
        try
        {
            await _k.Konteks.Db.Checklist.CentangAsync(lokasi.Id, tanggal, aksiId, baru, pengguna.Id);
        }
        catch
        {
            if (!IsDisposed) baris.Cells[KolomCentang].Value = lama; // kembalikan centang; galat ditampilkan oleh pemanggil
            throw;
        }

        // Segarkan baris ini dari database (nama pencentang dan waktu diisi oleh fungsi SQL).
        try
        {
            var segar = await _k.Konteks.Db.Checklist.HarianAsync(lokasi.Id, tanggal, LevelTerpilih);
            var item = segar.FirstOrDefault(i => i.AksiId == aksiId);
            if (item is not null && !IsDisposed)
            {
                baris.Cells[KolomCentang].Value = item.Selesai;
                baris.Cells[KolomOleh].Value = RingkasCentang(item);
                return;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            PencatatGalat.Catat("Centang tersimpan tetapi baris gagal disegarkan", ex);
        }
        if (!IsDisposed)
            baris.Cells[KolomOleh].Value = baru ? $"{pengguna.Nama} · {WaktuWib.Sekarang().ToString("dd MMM HH:mm", Tema.Budaya)}" : "-";
    }

    private static string RingkasCentang(ItemChecklist item)
    {
        if (!item.Selesai) return "-";
        string oleh = string.IsNullOrWhiteSpace(item.DicentangOleh) ? "?" : item.DicentangOleh;
        return item.WaktuCentang is { } w ? $"{oleh} · {w.ToString("dd MMM HH:mm", Tema.Budaya)}" : oleh;
    }

    private void TampilkanInfo(string teks)
    {
        _info.Text = teks;
        _info.Visible = true;
    }
}
