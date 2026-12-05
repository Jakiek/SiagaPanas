namespace SiagaPanas.App.Ui.Kontrol;

public enum JenisSnackbar { Info, Peringatan, Galat }

/// <summary>Pesan di bagian bawah halaman yang hilang sendiri setelah 4 detik. Tersembunyi (tidak memakai ruang) saat tidak dipakai.</summary>
public sealed class Snackbar : Panel
{
    private const int DurasiMs = 4000;

    private readonly Label _teks;
    private readonly System.Windows.Forms.Timer _timer;

    public Snackbar()
    {
        Dock = DockStyle.Bottom;
        Height = 44;
        Visible = false;
        Padding = new Padding(16, 0, 16, 0);

        _teks = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = Tema.Dasar,
            AutoEllipsis = true,
        };
        Controls.Add(_teks);

        _timer = new System.Windows.Forms.Timer { Interval = DurasiMs };
        _timer.Tick += (_, _) => Sembunyikan();
    }

    public void Tampilkan(string pesan, JenisSnackbar jenis = JenisSnackbar.Info)
    {
        if (IsDisposed) return;
        (Color latar, Color teks) = jenis switch
        {
            JenisSnackbar.Peringatan => (Tema.WarnaLevel(Core.Model.LevelRisiko.Waspada), Tema.TeksUtama),
            JenisSnackbar.Galat => (Tema.WarnaLevel(Core.Model.LevelRisiko.Bahaya), Color.White),
            _ => (Tema.Sidebar, Color.White),
        };
        BackColor = latar;
        _teks.BackColor = latar;
        _teks.ForeColor = teks;
        _teks.Text = pesan;
        Visible = true;
        _timer.Stop();
        _timer.Start();
    }

    public void Sembunyikan()
    {
        _timer.Stop();
        if (!IsDisposed) Visible = false;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}
