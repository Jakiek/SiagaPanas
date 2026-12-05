using SiagaPanas.App.Ui.Halaman.Jelajah;
using SiagaPanas.App.Ui.Kontrol;
using SiagaPanas.Core;
using SiagaPanas.Core.Layanan;

namespace SiagaPanas.App.Ui.Halaman;

/// <summary>H5 Jelajah Kota: peringkat heat index maksimum 7 hari di kota referensi (satu permintaan), tabel dan grafik batang berwarna level.</summary>
public sealed class JelajahKotaHalaman : HalamanBasis
{
    private const int KolomPeringkat = 0, KolomKota = 1, KolomProvinsi = 2, KolomHi = 3, KolomLevel = 4, KolomHari = 5;

    private readonly TombolPrimer _muat = new() { Text = "Muat peringkat" };
    private readonly Label _status = Tema.BuatLabel("Belum dimuat. Klik \"Muat peringkat\".", sekunder: true);
    private readonly DataGridView _grid = new();
    private readonly ScottPlot.WinForms.FormsPlot _plot = new() { Dock = DockStyle.Fill };
    private readonly Kartu _kartuGrafik = new() { Judul = "Heat index maksimum per kota (7 hari ke depan)", Dock = DockStyle.Fill, Margin = new Padding(0, 8, 0, 0) };

    private IReadOnlyList<PeringkatKota> _hasil = [];
    private bool _modeContohSaatMuat;

    public JelajahKotaHalaman(KonteksAplikasi konteks) : base(konteks)
    {
        BangunGrid();
        _status.Anchor = AnchorStyles.Left;
        _status.Margin = new Padding(8, 0, 3, 0);
        var petunjuk = Tema.BuatLabel("Klik dua kali pada baris untuk menambahkan kota sebagai lokasi.", sekunder: true);
        petunjuk.Font = Tema.Kecil;
        petunjuk.Anchor = AnchorStyles.Left;
        petunjuk.Margin = new Padding(8, 0, 3, 0);

        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
        };
        bar.Controls.Add(_muat);
        bar.Controls.Add(_status);
        bar.Controls.Add(petunjuk);

        _kartuGrafik.Isi.Controls.Add(_plot);
        TampilkanGrafikKosong();

        var tata = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent, Margin = Padding.Empty };
        tata.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tata.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tata.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        tata.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
        tata.Controls.Add(bar, 0, 0);
        tata.Controls.Add(_grid, 0, 1);
        tata.Controls.Add(_kartuGrafik, 0, 2);
        Badan.Controls.Add(tata);

        _muat.Click += async (_, _) => await JalankanAmanAsync(MuatPeringkatAsync, "Gagal memuat peringkat kota.");
        _grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0) TambahDariBaris(e.RowIndex);
        };
        _grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter || _grid.CurrentRow is null) return;
            e.Handled = true;
            TambahDariBaris(_grid.CurrentRow.Index);
        };
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public override string Judul => "Jelajah Kota";

    public override Task MuatAsync()
    {
        // Peringkat dimuat atas permintaan (satu request ke Open-Meteo). Hasil lama dibuang jika mode data berubah.
        if (_hasil.Count > 0 && _modeContohSaatMuat != Konteks.PakaiDataContoh)
        {
            _hasil = [];
            _grid.Rows.Clear();
            TampilkanGrafikKosong();
            _status.Text = "Mode data berubah. Klik \"Muat peringkat\" untuk memuat ulang.";
        }
        return Task.CompletedTask;
    }

    private void BangunGrid()
    {
        Tema.GayakanGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.Margin = new Padding(0, 8, 0, 0);
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Peringkat", FillWeight = 11, MinimumWidth = 70 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Kota", FillWeight = 18 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Provinsi", FillWeight = 21 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Heat index maks (°C)", FillWeight = 17 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Level maks", FillWeight = 17 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Hari terpanas", FillWeight = 18 });
        _grid.Columns[KolomHi].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        _grid.Columns[KolomLevel].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
    }

    private async Task MuatPeringkatAsync()
    {
        var kota = await Konteks.Db.Referensi.KotaReferensiAsync();
        if (kota.Count == 0)
        {
            TampilkanPeringatan("Daftar kota referensi kosong. Jalankan skrip seed database.");
            return;
        }

        // Satu permintaan multi-koordinat untuk semua kota.
        var hasil = await Konteks.Jelajah.PeringkatAsync(kota);
        if (IsDisposed) return;
        _hasil = hasil;
        _modeContohSaatMuat = Konteks.PakaiDataContoh;

        IsiGrid(hasil);
        GambarGrafik(hasil);

        string waktu = WaktuWib.Sekarang().ToString("dd MMM yyyy HH:mm", Tema.Budaya);
        _status.Text = hasil.Count == 0
            ? "Tidak ada data cuaca untuk kota mana pun."
            : Konteks.PakaiDataContoh
                ? $"Data contoh (mode demo), dimuat {waktu} WIB."
                : $"Dimuat {waktu} WIB. Sumber: Open-Meteo (CC BY 4.0).";
        if (hasil.Count < kota.Count && hasil.Count > 0)
            TampilkanPeringatan($"{kota.Count - hasil.Count} kota dilewati karena tidak ada data cuaca.");
    }

    private void IsiGrid(IReadOnlyList<PeringkatKota> hasil)
    {
        _grid.SuspendLayout();
        try
        {
            _grid.Rows.Clear();
            foreach (var p in hasil)
            {
                int indeks = _grid.Rows.Add(
                    p.Peringkat.ToString(Tema.Budaya),
                    p.Kota.Nama,
                    p.Kota.Provinsi,
                    p.HeatIndexMaksC.ToString("0.0", Tema.Budaya),
                    Tema.NamaLevel(p.LevelMaks),
                    p.HariTerpanas.ToString("dddd, dd MMM", Tema.Budaya));
                var baris = _grid.Rows[indeks];
                baris.Tag = p;
                var warna = Tema.WarnaLevel(p.LevelMaks);
                var gaya = baris.Cells[KolomLevel].Style;
                gaya.BackColor = warna;
                gaya.ForeColor = Tema.TeksKontras(warna);
                gaya.SelectionBackColor = warna;
                gaya.SelectionForeColor = Tema.TeksKontras(warna);
                gaya.Font = Tema.Tebal;
            }
            _grid.ClearSelection();
        }
        finally
        {
            _grid.ResumeLayout();
        }
    }

    private void GambarGrafik(IReadOnlyList<PeringkatKota> hasil)
    {
        var batang = hasil.Select(p =>
        {
            var w = Tema.WarnaLevel(p.LevelMaks);
            return new DataBatang(p.Kota.Nama, Math.Round(p.HeatIndexMaksC, 1), GrafikBatang.DariRgb(w.R, w.G, w.B));
        }).ToList();
        GrafikBatang.Gambar(_plot.Plot, batang, "Heat index maks (°C)", "0.0", rotasiLabelDerajat: -35);
        _plot.Refresh();
    }

    private void TampilkanGrafikKosong()
    {
        GrafikBatang.Gambar(_plot.Plot, [], "Heat index maks (°C)", "0.0");
        _plot.Refresh();
    }

    private void TambahDariBaris(int indeks)
    {
        if (indeks < 0 || indeks >= _grid.Rows.Count || _grid.Rows[indeks].Tag is not PeringkatKota peringkat) return;
        if (Konteks.PenggunaAktif?.BolehMengubahLokasi() != true)
        {
            TampilkanInfo("Hanya Admin yang dapat menambahkan lokasi.");
            return;
        }

        using var dialog = new DialogTambahDariKota(Konteks, peringkat.Kota);
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK) TampilkanInfo("Lokasi ditambahkan");
    }
}
