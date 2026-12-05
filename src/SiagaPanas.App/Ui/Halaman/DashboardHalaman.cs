using SiagaPanas.App.Ui.Halaman.Dashboard;
using SiagaPanas.App.Ui.Kontrol;
using SiagaPanas.Core;
using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Halaman;

/// <summary>
/// H1 Dashboard: kondisi saat ini (disegarkan tiap 10 menit), grafik heat index 7 hari, jam berbahaya hari ini,
/// dan kegiatan yang bentrok 7 hari ke depan untuk lokasi terpilih.
/// Tata letak: bilah atas; baris 1 [kartu kondisi | jam berbahaya]; baris 2 [grafik | kegiatan bentrok].
/// Dua daftar diletakkan di samping kartu/grafik (bukan ditumpuk) supaya tetap terbaca di 1366x768 skala 125%.
/// </summary>
public sealed class DashboardHalaman : HalamanBasis
{
    private static readonly TimeSpan JedaKartu = TimeSpan.FromMinutes(10);

    /// <summary>Tinggi minimum isi (satuan 96 dpi); di bawah ini halaman bergulir vertikal, bukan memampatkan grafik.</summary>
    private const int TinggiMinimum = 450;

    private readonly PemilihLokasi _pemilih = new();
    private readonly TombolSekunder _segarkan = new() { Text = "Segarkan" };
    private readonly Label _diperbarui = Tema.BuatLabel("", sekunder: true);
    private readonly KartuKondisi _kartu = new();
    private readonly KartuJamBerbahaya _jam = new();
    private readonly KartuKegiatanBentrok _bentrok = new();
    private readonly KartuGrafikHeatIndex _grafik = new();
    private readonly Panel _gulir = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Transparent };
    private readonly Panel _kosong = new() { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
    private readonly Label _pesanKosong = Tema.BuatLabel("");
    private readonly TombolPrimer _bukaLokasi = new() { Text = "Buka Lokasi Saya" };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = (int)JedaKartu.TotalMilliseconds };

    private int _versi;                 // naik tiap muat penuh/ganti lokasi; hasil lama dibuang
    private bool _tekanEvent;           // true selama pemilih dimuat ulang oleh MuatAsync
    private bool _kartuBerjalan;        // mencegah refresh kartu bertumpuk
    private bool _kartuPunyaData;
    private int? _idTampil;             // lokasi yang isinya sedang tampil

    public DashboardHalaman(KonteksAplikasi konteks) : base(konteks)
    {
        _timer.Tick += SaatTimer;
        _pemilih.LokasiBerubah += SaatLokasiBerubah;
        _segarkan.Click += (_, _) => _ = MuatDenganAmanAsync();
        _bukaLokasi.Click += (_, _) => Konteks.BukaHalaman(HalamanId.LokasiSaya);
        _bentrok.KegiatanDibuka += (_, k) => Konteks.BukaHalaman(HalamanId.JadwalKegiatan, k.Id);
        _gulir.SizeChanged += (_, _) => TerapkanTinggiMinimum();
        ParentChanged += (_, _) => AturTimer();
        VisibleChanged += (_, _) => AturTimer();

        BangunTataLetak();
        KosongkanIsi("Belum ada data.");
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public override string Judul => "Dashboard";

    // ------------------------------------------------------------------ Tata letak

    private void BangunTataLetak()
    {
        SuspendLayout();

        // Bilah atas: pemilih lokasi, tombol Segarkan, label waktu.
        var atas = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, RowCount = 1,
            BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, 8),
        };
        atas.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        atas.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        atas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        atas.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _pemilih.Anchor = AnchorStyles.Left;
        _segarkan.Anchor = AnchorStyles.Left;
        _segarkan.Margin = new Padding(8, 0, 8, 0);
        _diperbarui.Anchor = AnchorStyles.Left;
        _diperbarui.Margin = new Padding(4, 0, 0, 0);
        atas.Controls.Add(_pemilih, 0, 0);
        atas.Controls.Add(_segarkan, 1, 0);
        atas.Controls.Add(_diperbarui, 2, 0);

        var baris1 = DuaKolom(_kartu, _jam, 58, new Padding(0, 0, 0, 8));
        var baris2 = DuaKolom(_grafik, _bentrok, 55, Padding.Empty);

        var utama = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent, Margin = Padding.Empty,
        };
        utama.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        utama.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        utama.RowStyles.Add(new RowStyle(SizeType.Percent, 36));
        utama.RowStyles.Add(new RowStyle(SizeType.Percent, 64));
        utama.Controls.Add(atas, 0, 0);
        utama.Controls.Add(baris1, 0, 1);
        utama.Controls.Add(baris2, 0, 2);
        _gulir.Controls.Add(utama);

        // Keadaan kosong (belum ada lokasi): pesan dan tombol/petunjuk di tengah.
        var tengah = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 1, BackColor = Color.Transparent };
        tengah.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tengah.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var kolom = new FlowLayoutPanel
        {
            AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false,
            Anchor = AnchorStyles.None, BackColor = Color.Transparent,
        };
        var judul = new Label
        {
            Text = "Belum ada lokasi", AutoSize = true, Font = Tema.JudulKartu, ForeColor = Tema.TeksUtama,
            BackColor = Color.Transparent, Margin = new Padding(3, 3, 3, 8),
        };
        _pesanKosong.Margin = new Padding(3, 0, 3, 12);
        _bukaLokasi.Margin = new Padding(3);
        kolom.Controls.Add(judul);
        kolom.Controls.Add(_pesanKosong);
        kolom.Controls.Add(_bukaLokasi);
        tengah.Controls.Add(kolom, 0, 0);
        _kosong.Controls.Add(tengah);

        Badan.Controls.Add(_gulir);
        Badan.Controls.Add(_kosong);
        ResumeLayout(true);
    }

    private static TableLayoutPanel DuaKolom(Control kiri, Control kanan, float persenKiri, Padding margin)
    {
        var tata = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent, Margin = margin,
        };
        tata.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, persenKiri));
        tata.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100 - persenKiri));
        tata.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kiri.Dock = DockStyle.Fill;
        kiri.Margin = new Padding(0, 0, 6, 0);
        kanan.Dock = DockStyle.Fill;
        kanan.Margin = new Padding(6, 0, 0, 0);
        tata.Controls.Add(kiri, 0, 0);
        tata.Controls.Add(kanan, 1, 0);
        return tata;
    }

    /// <summary>Jaga tinggi minimum (diskalakan dengan DPI saat ini) agar grafik tidak terlalu pendek; selebihnya bergulir.</summary>
    private void TerapkanTinggiMinimum()
    {
        int tinggi = (int)Math.Round(TinggiMinimum * DeviceDpi / 96.0);
        if (_gulir.AutoScrollMinSize.Height != tinggi) _gulir.AutoScrollMinSize = new Size(0, tinggi);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        TerapkanTinggiMinimum();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        TerapkanTinggiMinimum();
    }

    // ------------------------------------------------------------------ Muat

    public override async Task MuatAsync()
    {
        _tekanEvent = true;
        try
        {
            await _pemilih.MuatAsync(Konteks.Db.Lokasi);
        }
        finally
        {
            _tekanEvent = false;
        }
        if (IsDisposed) return;

        if (_pemilih.LokasiTerpilih is null)
        {
            _versi++;
            _idTampil = null;
            TampilkanKeadaanKosong();
            AturTimer();
            return;
        }

        _kosong.Visible = false;
        _gulir.Visible = true;
        await MuatSemuaAsync();
        AturTimer();
    }

    private void TampilkanKeadaanKosong()
    {
        bool admin = Konteks.PenggunaAktif?.BolehMengubahLokasi() == true;
        _pesanKosong.Text = admin
            ? "Tambahkan lokasi (sekolah, puskesmas, tempat kerja, atau lapangan) untuk melihat kondisi panas."
            : "Belum ada lokasi yang dipantau. Minta Admin menambahkan lokasi lewat menu Lokasi Saya.";
        _bukaLokasi.Visible = admin;
        _gulir.Visible = false;
        _kosong.Visible = true;
    }

    private void SaatLokasiBerubah(object? sender, EventArgs e)
    {
        if (_tekanEvent || IsDisposed) return;
        _ = JalankanAmanAsync(MuatSemuaAsync, "Gagal memuat dashboard.");
    }

    /// <summary>Memuat kartu, grafik, dan kedua daftar untuk lokasi terpilih. Setiap bagian gagal sendiri-sendiri (halaman tetap bisa dipakai).</summary>
    private async Task MuatSemuaAsync()
    {
        var lokasi = _pemilih.LokasiTerpilih;
        if (lokasi is null || IsDisposed) return;

        int versi = ++_versi;
        var risiko = Konteks.Risiko; // baca segar: diganti saat mode data contoh berubah
        var sekarang = WaktuWib.Sekarang();

        if (_idTampil != lokasi.Id) KosongkanIsi("Memuat…");
        _idTampil = lokasi.Id;

        var tKondisi = CobaAsync(() => risiko.KondisiSaatIniAsync(lokasi), "Gagal memuat kondisi saat ini.");
        var tPrakiraan = CobaAsync(() => risiko.PrakiraanRisikoAsync(lokasi), "Gagal memuat prakiraan cuaca.");
        var tBentrok = CobaAsync(() => PemeriksaKegiatanMendatang.PeriksaAsync(Konteks, lokasi, sekarang), "Gagal memeriksa kegiatan.");
        await Task.WhenAll(tKondisi, tPrakiraan, tBentrok);
        if (versi != _versi || IsDisposed) return;

        var (kondisi, galatKondisi) = tKondisi.Result;
        if (kondisi is not null)
        {
            _kartu.Tampilkan(kondisi);
            _kartuPunyaData = true;
        }
        else
        {
            _kartu.Kosongkan(galatKondisi ?? "Kondisi saat ini tidak tersedia.");
            _kartuPunyaData = false;
        }

        var (prakiraan, galatPrakiraan) = tPrakiraan.Result;
        if (prakiraan is not null)
        {
            _grafik.Tampilkan(prakiraan.Penilaian, sekarang, KeteranganSumber(prakiraan.Prakiraan));
            _jam.Tampilkan(LayananRisiko.JamBerbahaya(prakiraan.Penilaian, DateOnly.FromDateTime(sekarang)));
        }
        else
        {
            string pesan = galatPrakiraan ?? "Prakiraan cuaca tidak tersedia.";
            _grafik.Kosongkan(pesan);
            _jam.Kosongkan(pesan);
        }

        var (barisBentrok, galatBentrok) = tBentrok.Result;
        if (barisBentrok is not null) _bentrok.Tampilkan(barisBentrok);
        else _bentrok.Kosongkan(galatBentrok ?? "Kegiatan tidak dapat diperiksa.");

        TandaiDiperbarui();
    }

    private void KosongkanIsi(string pesan)
    {
        _kartu.Kosongkan(pesan);
        _kartuPunyaData = false;
        _grafik.Kosongkan(pesan);
        _jam.Kosongkan(pesan);
        _bentrok.Kosongkan(pesan);
        _diperbarui.Text = "";
    }

    private void TandaiDiperbarui()
    {
        _diperbarui.ForeColor = Tema.TeksSekunder;
        _diperbarui.Text = "Diperbarui " + WaktuWib.Sekarang().ToString("HH:mm", Tema.Budaya);
    }

    private static string? KeteranganSumber(HasilPrakiraan hasil) => hasil.Sumber switch
    {
        SumberData.Cache => "data terakhir: " + hasil.DiambilPada.LocalDateTime.ToString("d MMM HH:mm", Tema.Budaya),
        SumberData.DataContoh => "data contoh",
        _ => null,
    };

    /// <summary>Menjalankan kerja; galat cuaca (pesan sudah Indonesia) dikembalikan sebagai teks, bukan dilempar.</summary>
    private static async Task<(T? Nilai, string? Galat)> CobaAsync<T>(Func<Task<T>> kerja, string pesanUmum) where T : class
    {
        try
        {
            return (await kerja(), null);
        }
        catch (OperationCanceledException)
        {
            return (null, null);
        }
        catch (GalatCuacaException ex)
        {
            PencatatGalat.Catat(pesanUmum, ex);
            return (null, ex.Message);
        }
        catch (Exception ex)
        {
            PencatatGalat.Catat(pesanUmum, ex);
            return (null, pesanUmum);
        }
    }

    // ------------------------------------------------------------------ Timer kartu kondisi

    /// <summary>Halaman benar-benar sedang tampil (terpasang di FormUtama dan terlihat).</summary>
    private bool Tampil => IsHandleCreated && !IsDisposed && Parent is not null && Visible;

    /// <summary>Timer hanya berjalan saat halaman tampil dan ada lokasi.</summary>
    private void AturTimer()
    {
        if (Tampil && _pemilih.LokasiTerpilih is not null) _timer.Start();
        else _timer.Stop();
    }

    /// <summary>
    /// Menyegarkan HANYA kartu kondisi. Sengaja tidak lewat JalankanAmanAsync supaya halaman tidak dinonaktifkan tiap 10 menit;
    /// galat dicatat dan ditampilkan di kartu/label.
    /// </summary>
    private async void SaatTimer(object? sender, EventArgs e)
    {
        if (!Tampil)
        {
            _timer.Stop();
            return;
        }
        if (Sibuk || _kartuBerjalan) return;
        var lokasi = _pemilih.LokasiTerpilih;
        if (lokasi is null) return;

        _kartuBerjalan = true;
        int versi = _versi;
        try
        {
            var hasil = await Konteks.Risiko.KondisiSaatIniAsync(lokasi); // baca segar tiap kali
            if (Basi(versi, lokasi)) return;
            _kartu.Tampilkan(hasil);
            _kartuPunyaData = true;
            TandaiDiperbarui();
        }
        catch (OperationCanceledException)
        {
            // dibatalkan sengaja
        }
        catch (Exception ex)
        {
            string pesan = ex is GalatCuacaException ? ex.Message : "Gagal memperbarui kondisi saat ini.";
            PencatatGalat.Catat("Gagal menyegarkan kartu kondisi (timer)", ex);
            if (Basi(versi, lokasi)) return;
            if (_kartuPunyaData)
            {
                // Data lama tetap tampil; beri tahu lewat label waktu.
                _diperbarui.ForeColor = Tema.WarnaLevel(LevelRisiko.SangatWaspada);
                _diperbarui.Text = "Gagal memperbarui; data sebelumnya ditampilkan.";
            }
            else
            {
                _kartu.Kosongkan(pesan);
            }
        }
        finally
        {
            _kartuBerjalan = false;
        }
    }

    private bool Basi(int versi, Lokasi lokasi) =>
        versi != _versi || IsDisposed || _pemilih.LokasiTerpilih?.Id != lokasi.Id;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Stop();
            _timer.Dispose();
        }
        base.Dispose(disposing);
    }
}
