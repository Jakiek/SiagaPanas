using System.Globalization;
using SiagaPanas.App.Ui;
using SiagaPanas.App.Ui.Dialog;
using SiagaPanas.Core.Layanan;
using SiagaPanas.Data;

namespace SiagaPanas.App;

static class Program
{
    /// <summary>Titik masuk aplikasi desktop SiagaPanas.</summary>
    [STAThread]
    static void Main()
    {
        var id = new CultureInfo("id-ID");
        CultureInfo.DefaultThreadCurrentCulture = id;
        CultureInfo.DefaultThreadCurrentUICulture = id;
        Thread.CurrentThread.CurrentCulture = id;
        Thread.CurrentThread.CurrentUICulture = id;

        // Harus sebelum form pertama dibuat.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => LaporkanGalat(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => LaporkanGalat(e.ExceptionObject as Exception ?? new Exception(e.ExceptionObject?.ToString()));
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            PencatatGalat.Catat("Task tak teramati", e.Exception);
            e.SetObserved();
        };

        // ApplicationHighDpiMode=PerMonitorV2 diatur di csproj dan diterapkan oleh Initialize().
        ApplicationConfiguration.Initialize();
        Application.Run(new PeluncurAplikasi());
    }

    private static void LaporkanGalat(Exception ex)
    {
        PencatatGalat.Catat("Galat tak tertangani", ex);
        try
        {
            MessageBox.Show("Terjadi galat tak terduga. Rincian dicatat di data/galat.log.\n\nJika masalah berulang, tutup dan buka lagi aplikasi.",
                "SiagaPanas", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch
        {
            // Tidak ada lagi yang bisa dilakukan.
        }
    }

    /// <summary>
    /// Form pembuka kecil (tampilan "memuat") yang menjalankan alur startup secara async di thread UI:
    /// koneksi (Pengaturan jika perlu) → Masuk → FormUtama → Keluar kembali ke Masuk. Menutupnya mengakhiri aplikasi.
    /// </summary>
    private sealed class PeluncurAplikasi : Form
    {
        private readonly Label _status;

        public PeluncurAplikasi()
        {
            Text = "SiagaPanas";
            Font = Tema.Dasar;
            BackColor = Tema.Sidebar;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(420, 150);
            ShowInTaskbar = true;

            _status = new Label
            {
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.White,
                Font = Tema.JudulKartu, Text = "SiagaPanas\nMemeriksa koneksi database…",
            };
            Controls.Add(_status);
            Shown += async (_, _) => await AlurAsync();
        }

        private async Task AlurAsync()
        {
            try
            {
                await JalankanAlurAsync();
            }
            catch (Exception ex)
            {
                PencatatGalat.Catat("Alur startup gagal", ex);
                MessageBox.Show(this, "Aplikasi tidak dapat dimulai. Rincian dicatat di data/galat.log.", "SiagaPanas",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Close();
            }
        }

        private async Task JalankanAlurAsync()
        {
            var konfigurasi = KonfigurasiAplikasi.Muat();
            while (true)
            {
                if (!await PastikanKoneksiAsync(konfigurasi)) return;

                var konteks = await KonteksAplikasi.BuatAsync(konfigurasi);
                using (var masuk = new DialogMasuk(konteks))
                {
                    var hasil = masuk.ShowDialog(this);
                    if (hasil == DialogResult.Retry) continue; // koneksi diubah: bangun ulang
                    if (hasil != DialogResult.OK || masuk.PenggunaMasuk is null) return;
                    konteks.PenggunaAktif = masuk.PenggunaMasuk;
                }

                Hide();
                using (var utama = new FormUtama(konteks))
                {
                    var hasil = utama.ShowDialog();
                    if (hasil != DialogResult.Retry) return;
                }
                Show();
                _status.Text = "SiagaPanas\nMemeriksa koneksi database…";
            }
        }

        /// <summary>Konfigurasi lengkap dan koneksi berhasil, atau Dialog Pengaturan sampai berhasil. False jika pengguna membatalkan.</summary>
        private async Task<bool> PastikanKoneksiAsync(KonfigurasiAplikasi konfigurasi)
        {
            string? pesan = null;
            while (true)
            {
                if (konfigurasi.Lengkap)
                {
                    var uji = await UjiAsync(konfigurasi.ConnectionString);
                    if (uji.Berhasil) return true;
                    pesan = uji.Pesan;
                }
                else
                {
                    pesan = "Koneksi database belum diisi. Lengkapi lalu simpan.";
                }

                using var dialog = new DialogPengaturan(konfigurasi, null, pesan);
                if (dialog.ShowDialog(this) != DialogResult.OK) return false;
                _status.Text = "SiagaPanas\nMemeriksa koneksi database…";
            }
        }

        private static async Task<HasilUjiKoneksi> UjiAsync(string connectionString)
        {
            try
            {
                return await new BasisData(connectionString).UjiKoneksiAsync();
            }
            catch (Exception ex)
            {
                PencatatGalat.Catat("Uji koneksi gagal", ex);
                return new HasilUjiKoneksi(false, "Koneksi database gagal. Rincian ada di data/galat.log.");
            }
        }
    }
}
