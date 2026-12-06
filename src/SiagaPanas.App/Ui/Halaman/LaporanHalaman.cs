using System.ComponentModel;
using System.Diagnostics;
using ScottPlot.WinForms;
using SiagaPanas.App.Ui.Halaman.AksiInsiden;
using SiagaPanas.App.Ui.Halaman.Jelajah;
using SiagaPanas.App.Ui.Halaman.Laporan;
using SiagaPanas.App.Ui.Kontrol;
using SiagaPanas.Core;
using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Halaman;

/// <summary>
/// H6 Laporan (Admin): ringkasan bulanan per lokasi (hari per level, insiden, kegiatan dipindah/dibatalkan),
/// tabel insiden bulan itu, dan Ekspor PDF (QuestPDF).
/// </summary>
public sealed class LaporanHalaman : HalamanBasis
{
    private static readonly string[] WarnaLevelHex = ["#2E7D32", "#F9A825", "#EF6C00", "#C62828", "#6A1B9A"];

    private readonly PemilihLokasi _pemilih = new() { Width = 300 };
    private readonly ComboBox _bulan = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140, Font = Tema.Dasar };
    private readonly NumericUpDown _tahun = new() { Minimum = 2020, Maximum = 2100, Width = 80, Font = Tema.Dasar };
    private readonly TombolPrimer _tombolTampilkan = new() { Text = "Tampilkan" };
    private readonly TombolSekunder _tombolPdf = new() { Text = "Ekspor PDF", Enabled = false };

    private readonly FormsPlot _grafik = new() { Dock = DockStyle.Fill };
    private readonly Label _kpiInsiden = BuatAngka();
    private readonly Label _kpiOrang = BuatAngka();
    private readonly Label _kpiDipindah = BuatAngka();
    private readonly Label _kpiDibatalkan = BuatAngka();
    private readonly DataGridView _grid = new();
    private readonly Label _labelKosong = Tema.BuatLabel("Pilih lokasi, bulan, dan tahun, lalu klik Tampilkan.", sekunder: true);

    private DataLaporanPdf? _dataTerakhir;

    public LaporanHalaman(KonteksAplikasi konteks) : base(konteks)
    {
        for (int b = 1; b <= 12; b++) _bulan.Items.Add(PembuatPdfLaporan.NamaBulan(b));
        var sekarang = WaktuWib.Sekarang();
        _bulan.SelectedIndex = sekarang.Month - 1;
        _tahun.Value = sekarang.Year;

        var atas = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true,
            BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, 8),
        };
        atas.Controls.AddRange([Label("Lokasi:"), _pemilih, Label("Bulan:"), _bulan, Label("Tahun:"), _tahun, _tombolTampilkan, _tombolPdf]);

        // KPI
        var kpi = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2, BackColor = Color.Transparent, Margin = Padding.Empty, AutoSize = true };
        for (int i = 0; i < 4; i++) kpi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        kpi.Controls.Add(_kpiInsiden, 0, 0);
        kpi.Controls.Add(_kpiOrang, 1, 0);
        kpi.Controls.Add(_kpiDipindah, 2, 0);
        kpi.Controls.Add(_kpiDibatalkan, 3, 0);
        kpi.Controls.Add(Tema.BuatLabel("Insiden", sekunder: true), 0, 1);
        kpi.Controls.Add(Tema.BuatLabel("Orang terdampak", sekunder: true), 1, 1);
        kpi.Controls.Add(Tema.BuatLabel("Kegiatan dipindah", sekunder: true), 2, 1);
        kpi.Controls.Add(Tema.BuatLabel("Kegiatan dibatalkan", sekunder: true), 3, 1);
        var kartuKpi = new Kartu { Judul = "Ringkasan", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) };
        kartuKpi.Isi.Controls.Add(kpi);

        var kartuGrafik = new Kartu { Judul = "Jumlah hari per level risiko (heat index harian tertinggi)", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0) };
        kartuGrafik.Isi.Controls.Add(_grafik);

        Tema.GayakanGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        foreach (var (judul, bobot) in new[] { ("Waktu", 22), ("Kategori", 20), ("Orang", 10), ("Tindakan", 30), ("Dicatat oleh", 18) })
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = judul, FillWeight = bobot, SortMode = DataGridViewColumnSortMode.NotSortable });
        var kartuInsiden = new Kartu { Judul = "Insiden bulan ini", Dock = DockStyle.Fill, Margin = new Padding(8, 0, 0, 0) };
        kartuInsiden.Isi.Controls.Add(_grid);

        var bawah = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent, Margin = Padding.Empty };
        bawah.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        bawah.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        bawah.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        bawah.Controls.Add(kartuGrafik, 0, 0);
        bawah.Controls.Add(kartuInsiden, 1, 0);

        var akar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.Transparent, Margin = Padding.Empty };
        akar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        akar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        akar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        // Tinggi dari ukuran font (bukan piksel tetap) agar label KPI tidak terpotong pada skala tampilan > 100%.
        akar.RowStyles.Add(new RowStyle(SizeType.Absolute, Tema.JudulKartu.Height + Tema.AngkaBesar.Height + Tema.Dasar.Height + 48));
        akar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        akar.Controls.Add(atas, 0, 0);
        akar.Controls.Add(_labelKosong, 0, 1);
        akar.Controls.Add(kartuKpi, 0, 2);
        akar.Controls.Add(bawah, 0, 3);
        Badan.Controls.Add(akar);

        KosongkanTampilan();
        _tombolTampilkan.Click += async (_, _) => await JalankanAmanAsync(TampilkanAsync, "Gagal memuat laporan.");
        _tombolPdf.Click += async (_, _) => await JalankanAmanAsync(EksporPdfAsync, "Gagal membuat PDF.");
        // Ganti lokasi, bulan, atau tahun membuat laporan yang tampil basi: PDF baru boleh diekspor setelah Tampilkan lagi.
        _pemilih.LokasiBerubah += (_, _) => BatalkanEkspor();
        _bulan.SelectedIndexChanged += (_, _) => BatalkanEkspor();
        _tahun.ValueChanged += (_, _) => BatalkanEkspor();
    }

    private void BatalkanEkspor()
    {
        _tombolPdf.Enabled = false;
        _dataTerakhir = null;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override string Judul => "Laporan";

    public override async Task MuatAsync()
    {
        await _pemilih.MuatAsync(Konteks.Db.Lokasi);
        if (_pemilih.LokasiTerpilih is null)
            _labelKosong.Text = "Belum ada lokasi. Tambahkan lokasi di halaman Lokasi Saya.";
    }

    private async Task TampilkanAsync()
    {
        var lokasi = _pemilih.LokasiTerpilih;
        if (lokasi is null)
        {
            TampilkanPeringatan("Pilih lokasi dulu.");
            return;
        }
        int bulan = _bulan.SelectedIndex + 1;
        int tahun = (int)_tahun.Value;

        var ringkasan = await Konteks.Db.Laporan.RingkasanBulananAsync(lokasi.Id, tahun, bulan);
        var awal = new DateTime(tahun, bulan, 1);
        var insiden = await Konteks.Db.Insiden.PerLokasiAsync(lokasi.Id, awal, awal.AddMonths(1));

        var namaPengguna = new Dictionary<int, string>();
        try
        {
            foreach (var p in await Konteks.Db.Pengguna.SemuaAsync()) namaPengguna[p.Id] = p.Nama;
        }
        catch (Exception ex)
        {
            PencatatGalat.Catat("Laporan: daftar pengguna", ex); // nama pencatat opsional
        }

        if (IsDisposed) return;
        var baris = insiden.OrderBy(i => i.Waktu).Select(i => new BarisInsidenPdf(
            i.Waktu, lokasi.Nama, NamaKategoriInsiden.Nama(i.Kategori), i.JumlahOrang, i.Tindakan,
            i.DicatatOleh is int id && namaPengguna.TryGetValue(id, out var n) ? n : "-")).ToList();

        _dataTerakhir = new DataLaporanPdf(lokasi.Nama, tahun, bulan, ringkasan.HariPerLevel,
            ringkasan.JumlahInsiden, ringkasan.OrangTerdampak, ringkasan.KegiatanDipindah, ringkasan.KegiatanDibatalkan,
            baris, WaktuWib.Sekarang(), Konteks.PenggunaAktif?.Nama ?? "-");

        _kpiInsiden.Text = ringkasan.JumlahInsiden.ToString(Tema.Budaya);
        _kpiOrang.Text = ringkasan.OrangTerdampak.ToString(Tema.Budaya);
        _kpiDipindah.Text = ringkasan.KegiatanDipindah.ToString(Tema.Budaya);
        _kpiDibatalkan.Text = ringkasan.KegiatanDibatalkan.ToString(Tema.Budaya);

        var batang = Enum.GetValues<LevelRisiko>()
            .Select(l => new DataBatang(Tema.NamaLevel(l), ringkasan.HariPerLevel.TryGetValue(l, out var h) ? h : 0,
                GrafikBatang.DariHex(WarnaLevelHex[(int)l])))
            .ToList();
        GrafikBatang.Gambar(_grafik.Plot, batang, "Hari", "0", rotasiLabelDerajat: 0);
        _grafik.Refresh();

        _grid.Rows.Clear();
        foreach (var b in baris)
            _grid.Rows.Add(b.Waktu.ToString("dd MMM yyyy HH:mm", Tema.Budaya), b.Kategori, b.JumlahOrang, b.Tindakan, b.DicatatOleh);

        int totalHari = ringkasan.HariPerLevel.Values.Sum();
        _labelKosong.Text = totalHari == 0
            ? $"Belum ada data penilaian risiko untuk {PembuatPdfLaporan.NamaBulan(bulan)} {tahun}. Buka Dashboard lokasi ini agar penilaian harian tersimpan."
            : $"Laporan {lokasi.Nama}, {PembuatPdfLaporan.NamaBulan(bulan)} {tahun}: {totalHari} hari berdata.";
        _tombolPdf.Enabled = true;
    }

    private async Task EksporPdfAsync()
    {
        if (_dataTerakhir is not DataLaporanPdf data)
        {
            TampilkanPeringatan("Klik Tampilkan dulu.");
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "Dokumen PDF (*.pdf)|*.pdf",
            FileName = PembuatPdfLaporan.NamaBerkasSaran(data.NamaLokasi, data.Tahun, data.Bulan),
            Title = "Simpan laporan PDF",
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        string jalur = dialog.FileName;

        await Task.Run(() => PembuatPdfLaporan.Simpan(data, jalur));
        TampilkanInfo("PDF tersimpan.");

        var buka = MessageBox.Show(this, $"Laporan tersimpan di:\n{jalur}\n\nBuka sekarang?", "Ekspor PDF",
            MessageBoxButtons.YesNo, MessageBoxIcon.Information);
        if (buka == DialogResult.Yes)
        {
            try
            {
                Process.Start(new ProcessStartInfo(jalur) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                PencatatGalat.Catat("Buka PDF", ex);
                TampilkanPeringatan("PDF tersimpan, tetapi tidak dapat dibuka otomatis.");
            }
        }
    }

    private void KosongkanTampilan()
    {
        foreach (var l in new[] { _kpiInsiden, _kpiOrang, _kpiDipindah, _kpiDibatalkan }) l.Text = "-";
        GrafikBatang.Gambar(_grafik.Plot, [], "Hari", "0");
        _grafik.Refresh();
    }

    private static Label BuatAngka() => new()
    {
        AutoSize = true, Font = Tema.AngkaBesar, ForeColor = Tema.TeksUtama, BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, 2),
    };

    private static Label Label(string teks)
    {
        var l = Tema.BuatLabel(teks, tebal: true);
        l.Margin = new Padding(8, 8, 4, 0);
        return l;
    }
}
