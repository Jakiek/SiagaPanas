using System.ComponentModel;
using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Dialog;

/// <summary>
/// D1. Login lewat LayananAkun. Hasil: OK (<see cref="PenggunaMasuk"/> terisi), Cancel (keluar aplikasi),
/// atau Retry (koneksi diubah lewat Pengaturan; pemanggil harus membangun ulang konteks).
/// </summary>
public sealed class DialogMasuk : DialogBasis
{
    private readonly KonteksAplikasi _konteks;
    private readonly TextBox _username = Tema.BuatKotakTeks();
    private readonly TextBox _password = Tema.BuatKotakTeks(sandi: true);

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Pengguna? PenggunaMasuk { get; private set; }

    public DialogMasuk(KonteksAplikasi konteks) : base("Masuk - SiagaPanas", new Size(400, 370), "Masuk", "Keluar")
    {
        ArgumentNullException.ThrowIfNull(konteks);
        _konteks = konteks;

        var judul = Tema.BuatLabel("SiagaPanas");
        judul.Font = Tema.JudulHalaman;
        var sub = Tema.BuatLabel("Masuk untuk melanjutkan.", sekunder: true);
        sub.Margin = new Padding(3, 0, 3, 12);

        var lUser = Tema.BuatLabel("Username");
        var lPass = Tema.BuatLabel("Password");

        var tautan = new LinkLabel
        {
            Text = "Pengaturan koneksi…",
            AutoSize = true,
            Font = Tema.Dasar,
            LinkColor = Tema.Aksen,
            ActiveLinkColor = Tema.AksenHover,
            Margin = new Padding(3, 12, 3, 0),
            TabStop = true,
        };
        tautan.LinkClicked += (_, _) => BukaPengaturan();

        _username.TabIndex = 0;
        _password.TabIndex = 1;
        tautan.TabIndex = 2;
        _username.MaxLength = 30;
        _password.MaxLength = 128;

        var tata = Tema.BuatTataVertikal();
        Tema.TambahBaris(tata, judul);
        Tema.TambahBaris(tata, sub);
        Tema.TambahBaris(tata, lUser);
        Tema.TambahBaris(tata, _username);
        Tema.TambahBaris(tata, lPass);
        Tema.TambahBaris(tata, _password);
        Tema.TambahBaris(tata, tautan);
        Isi.Controls.Add(tata);

        Shown += (_, _) => _username.Focus();
    }

    protected override bool Validasi()
    {
        if (string.IsNullOrWhiteSpace(_username.Text))
        {
            TampilkanGalat("Username wajib diisi.");
            _username.Focus();
            return false;
        }
        if (_password.Text.Length == 0)
        {
            TampilkanGalat("Password wajib diisi.");
            _password.Focus();
            return false;
        }
        return true;
    }

    protected override async Task<bool> ProsesOkAsync()
    {
        try
        {
            var hasil = await _konteks.Akun.MasukAsync(_username.Text, _password.Text);
            if (!hasil.Berhasil)
            {
                TampilkanGalat(hasil.PesanUntukPengguna ?? "Username atau password salah.");
                _password.Clear();
                // Fokus dipindah setelah isi dialog aktif kembali.
                BeginInvoke(new Action(() => _password.Focus()));
                return false;
            }
            PenggunaMasuk = hasil.Pengguna;
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            PencatatGalat.Catat("Masuk gagal", ex);
            TampilkanGalat("Tidak dapat masuk. Periksa koneksi database lewat \"Pengaturan koneksi…\".");
            return false;
        }
    }

    private void BukaPengaturan()
    {
        using var dialog = new DialogPengaturan(_konteks.Konfigurasi, _konteks);
        if (dialog.ShowDialog(this) != DialogResult.OK || !dialog.KoneksiBerubah) return;
        MessageBox.Show(this, "Koneksi database diubah. Aplikasi akan memuat ulang koneksi.", "Pengaturan",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
        DialogResult = DialogResult.Retry;
    }
}
