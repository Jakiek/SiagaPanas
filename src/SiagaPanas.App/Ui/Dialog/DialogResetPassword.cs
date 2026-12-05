using SiagaPanas.Core.Keamanan;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Dialog;

/// <summary>Admin mengatur ulang password pengguna lain (tanpa password lama).</summary>
public sealed class DialogResetPassword : DialogBasis
{
    private readonly KonteksAplikasi _konteks;
    private readonly Pengguna _pengguna;
    private readonly TextBox _baru = Tema.BuatKotakTeks(sandi: true);
    private readonly TextBox _ulangi = Tema.BuatKotakTeks(sandi: true);

    public DialogResetPassword(KonteksAplikasi konteks, Pengguna pengguna)
        : base("Reset password", new Size(420, 340), "Reset", "Batal")
    {
        ArgumentNullException.ThrowIfNull(konteks);
        ArgumentNullException.ThrowIfNull(pengguna);
        _konteks = konteks;
        _pengguna = pengguna;
        _baru.MaxLength = 128;
        _ulangi.MaxLength = 128;
        _baru.TabIndex = 0;
        _ulangi.TabIndex = 1;

        var tata = Tema.BuatTataVertikal();
        var info = Tema.BuatLabel($"Atur password baru untuk {pengguna.Username} ({pengguna.Nama}).");
        info.MaximumSize = new Size(360, 0);
        info.Margin = new Padding(3, 0, 3, 12);
        Tema.TambahBaris(tata, info);
        Tema.TambahBaris(tata, Tema.BuatLabel("Password baru"));
        Tema.TambahBaris(tata, _baru);
        Tema.TambahBaris(tata, Tema.BuatLabel("Ulangi password baru"));
        Tema.TambahBaris(tata, _ulangi);
        var petunjuk = Tema.BuatLabel("Minimal 8 karakter, memuat huruf dan angka.", sekunder: true);
        petunjuk.Font = Tema.Kecil;
        Tema.TambahBaris(tata, petunjuk);
        Isi.Controls.Add(tata);
        Shown += (_, _) => _baru.Focus();
    }

    protected override bool Validasi()
    {
        string? galat = PasswordHasher.ValidasiPassword(_baru.Text);
        if (galat is not null)
        {
            TampilkanGalat(galat);
            _baru.Focus();
            return false;
        }
        if (_baru.Text != _ulangi.Text)
        {
            TampilkanGalat("Ulangi password tidak sama.");
            _ulangi.Focus();
            return false;
        }
        return true;
    }

    protected override async Task<bool> ProsesOkAsync()
    {
        var hasil = await _konteks.Akun.ResetPasswordAsync(_pengguna.Id, _baru.Text);
        if (hasil.Berhasil) return true;
        TampilkanGalat(hasil.Pesan ?? "Gagal mengatur ulang password.");
        return false;
    }
}
