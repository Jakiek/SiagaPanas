using System.ComponentModel;
using SiagaPanas.App.Ui.Kontrol;
using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Layanan;

namespace SiagaPanas.App.Ui;

/// <summary>
/// Dasar semua halaman (H1-H7). Subclass menaruh isinya di <see cref="Badan"/> (bukan langsung di halaman,
/// supaya snackbar di bawah tetap punya tempat) dan membungkus setiap handler event dengan <see cref="JalankanAmanAsync"/>.
/// </summary>
public abstract class HalamanBasis : UserControl
{
    private readonly Snackbar _snackbar = new();
    private int _sibuk;

    /// <summary>Konteks aplikasi. Jangan menyimpan Risiko/Cuaca/Jelajah di field: objek itu diganti saat mode data contoh berubah.</summary>
    protected KonteksAplikasi Konteks { get; }

    /// <summary>Area isi halaman (Dock Fill, padding 16). Tambahkan kontrol/tata letak halaman ke sini.</summary>
    protected Panel Badan { get; }

    protected HalamanBasis(KonteksAplikasi konteks)
    {
        ArgumentNullException.ThrowIfNull(konteks);
        Konteks = konteks;

        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Dock = DockStyle.Fill;
        BackColor = Tema.Latar;
        Font = Tema.Dasar;

        Badan = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = Color.Transparent };
        // Fill ditambahkan lebih dulu daripada Bottom agar snackbar mengambil tempatnya lebih dulu.
        Controls.Add(Badan);
        Controls.Add(_snackbar);
        ResumeLayout(false);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public abstract string Judul { get; }

    /// <summary>Memuat/menyegarkan data. Dipanggil FormUtama setiap kali halaman ditampilkan (sudah dibungkus JalankanAmanAsync).</summary>
    public abstract Task MuatAsync();

    /// <summary>True jika ada perubahan yang belum disimpan; FormUtama menanyakan konfirmasi sebelum pindah halaman.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public virtual bool PunyaPerubahanBelumDisimpan => false;

    /// <summary>Parameter navigasi dari <c>KonteksAplikasi.BukaHalaman(id, parameter)</c>; dipanggil sebelum MuatAsync.</summary>
    public virtual void TerimaParameter(object parameter) { }

    /// <summary>True selama ada operasi di JalankanAmanAsync.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Sibuk => _sibuk > 0;

    /// <summary>Dipakai FormUtama: MuatAsync dengan penanganan galat seragam.</summary>
    public Task MuatDenganAmanAsync() => JalankanAmanAsync(MuatAsync, "Gagal memuat halaman.");

    /// <summary>
    /// Menjalankan aksi async dengan halaman dinonaktifkan dan kursor tunggu. Tidak pernah melempar:
    /// galat dicatat (PencatatGalat) dan ditampilkan di snackbar. GalatCuacaException (pesan sudah Indonesia) ditampilkan apa adanya.
    /// </summary>
    protected async Task JalankanAmanAsync(Func<Task> aksi, string pesanGagal)
    {
        ArgumentNullException.ThrowIfNull(aksi);
        MulaiSibuk();
        try
        {
            await aksi();
        }
        catch (OperationCanceledException)
        {
            // dibatalkan sengaja; bukan galat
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
            SelesaiSibuk();
        }
    }

    protected void TampilkanInfo(string pesan) => _snackbar.Tampilkan(pesan, JenisSnackbar.Info);
    protected void TampilkanPeringatan(string pesan) => _snackbar.Tampilkan(pesan, JenisSnackbar.Peringatan);
    protected void TampilkanGalat(string pesan) => _snackbar.Tampilkan(pesan, JenisSnackbar.Galat);

    private void MulaiSibuk()
    {
        if (++_sibuk != 1 || IsDisposed) return;
        Badan.Enabled = false;
        UseWaitCursor = true;
    }

    private void SelesaiSibuk()
    {
        if (--_sibuk != 0 || IsDisposed) return;
        Badan.Enabled = true;
        UseWaitCursor = false;
    }
}
