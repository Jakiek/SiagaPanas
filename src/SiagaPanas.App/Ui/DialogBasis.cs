using SiagaPanas.App.Ui.Kontrol;
using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Layanan;

namespace SiagaPanas.App.Ui;

/// <summary>
/// Dasar semua dialog: tombol OK/Batal standar (AcceptButton/CancelButton), ukuran tetap, tengah induk.
/// Tombol OK memanggil <see cref="Validasi"/>, lalu <see cref="ProsesOkAsync"/>; dialog ditutup dengan OK hanya jika keduanya berhasil.
/// Subclass menaruh kontrolnya di <see cref="Isi"/> dan menampilkan pesan di bawah form lewat <see cref="TampilkanGalat"/>/<see cref="TampilkanInfo"/>.
/// </summary>
public abstract class DialogBasis : Form
{
    private readonly Label _pesan;
    private readonly TombolPrimer _tombolOk;
    private readonly TombolSekunder _tombolBatal;
    private int _sibuk;

    /// <summary>Area isi dialog (Dock Fill, padding 16).</summary>
    protected Panel Isi { get; }

    protected Button TombolOk => _tombolOk;
    protected Button TombolBatal => _tombolBatal;

    protected DialogBasis(string judul, Size ukuranKlien, string teksOk = "OK", string teksBatal = "Batal")
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = judul;
        Font = Tema.Dasar;
        BackColor = Tema.Latar;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = ukuranKlien;

        Isi = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = Color.Transparent, TabIndex = 0 };

        _pesan = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(ukuranKlien.Width - 32, 0),
            Margin = new Padding(16, 4, 16, 8),
            Font = Tema.Dasar,
            Visible = false,
            TabStop = false,
            TabIndex = 1,
        };

        _tombolOk = new TombolPrimer { Text = teksOk, TabIndex = 0 };
        _tombolBatal = new TombolSekunder { Text = teksBatal, TabIndex = 1, DialogResult = DialogResult.Cancel };
        _tombolOk.Click += async (_, _) => await OkDiklikAsync();

        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(12, 8, 12, 8),
            BackColor = Tema.Kartu,
            Margin = Padding.Empty,
            TabIndex = 2,
        };
        bar.Controls.Add(_tombolOk);
        bar.Controls.Add(_tombolBatal);

        var akar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty };
        akar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        akar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        akar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        akar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        akar.Controls.Add(Isi, 0, 0);
        akar.Controls.Add(_pesan, 0, 1);
        akar.Controls.Add(bar, 0, 2);
        Controls.Add(akar);

        AcceptButton = _tombolOk;
        CancelButton = _tombolBatal;
        ResumeLayout(true);
    }

    /// <summary>Periksa isian. Jika tidak valid, tampilkan pesan (TampilkanGalat), fokuskan kontrolnya, dan kembalikan false.</summary>
    protected abstract bool Validasi();

    /// <summary>Pekerjaan setelah validasi (mis. login, simpan). Kembalikan false untuk membiarkan dialog terbuka.</summary>
    protected virtual Task<bool> ProsesOkAsync() => Task.FromResult(true);

    protected void TampilkanGalat(string pesan) => TampilkanPesan(pesan, Tema.WarnaLevel(Core.Model.LevelRisiko.Bahaya));
    protected void TampilkanInfo(string pesan) => TampilkanPesan(pesan, Tema.WarnaLevel(Core.Model.LevelRisiko.Aman));

    protected void SembunyikanPesan()
    {
        if (!IsDisposed) _pesan.Visible = false;
    }

    private void TampilkanPesan(string pesan, Color warna)
    {
        if (IsDisposed) return;
        _pesan.ForeColor = warna;
        _pesan.Text = pesan;
        _pesan.Visible = true;
    }

    /// <summary>Menjalankan aksi async dengan isi dialog dinonaktifkan; galat dicatat dan ditampilkan di bawah form. Tidak pernah melempar.</summary>
    protected async Task JalankanAmanAsync(Func<Task> aksi, string pesanGagal)
    {
        ArgumentNullException.ThrowIfNull(aksi);
        if (++_sibuk == 1 && !IsDisposed)
        {
            Isi.Enabled = false;
            _tombolOk.Enabled = false;
            UseWaitCursor = true;
        }
        try
        {
            await aksi();
        }
        catch (OperationCanceledException)
        {
        }
        catch (GalatCuacaException ex)
        {
            PencatatGalat.Catat(pesanGagal, ex);
            TampilkanGalat(ex.Message);
        }
        catch (Exception ex)
        {
            PencatatGalat.Catat(pesanGagal, ex);
            TampilkanGalat(pesanGagal);
        }
        finally
        {
            if (--_sibuk == 0 && !IsDisposed)
            {
                Isi.Enabled = true;
                _tombolOk.Enabled = true;
                UseWaitCursor = false;
            }
        }
    }

    private async Task OkDiklikAsync()
    {
        SembunyikanPesan();
        if (!Validasi()) return;
        bool lanjut = false;
        await JalankanAmanAsync(async () => lanjut = await ProsesOkAsync(), "Terjadi kesalahan. Coba lagi.");
        if (lanjut && !IsDisposed) DialogResult = DialogResult.OK;
    }

    /// <summary>ArgumentException menambahkan " (Parameter 'x')" ke pesan; dibuang agar aman tampil di UI.</summary>
    protected static string PesanBersih(Exception ex) => ex.Message.Split(" (Parameter", 2)[0];
}
