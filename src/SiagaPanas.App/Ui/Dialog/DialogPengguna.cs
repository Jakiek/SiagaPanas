using SiagaPanas.Core.Keamanan;
using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Dialog;

/// <summary>Tambah pengguna (ubah == null) atau ubah nama/peran pengguna yang ada. Admin tidak bisa menurunkan perannya sendiri.</summary>
public sealed class DialogPengguna : DialogBasis
{
    // Pengguna.Buat mewajibkan hash non-kosong. SimpanAsync (UPDATE) tidak pernah menyentuh password_hash
    // (kontrak IRepositoriPengguna), jadi nilai ini tidak pernah tersimpan.
    private const string HashTidakDipakai = "tidak-disimpan";

    private readonly KonteksAplikasi _konteks;
    private readonly Pengguna? _ubah;
    private readonly Peran[] _daftarPeran = Enum.GetValues<Peran>();
    private readonly TextBox _username = Tema.BuatKotakTeks();
    private readonly TextBox _nama = Tema.BuatKotakTeks();
    private readonly ComboBox _peran = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Font = Tema.Dasar,
        Anchor = AnchorStyles.Left | AnchorStyles.Right,
        Margin = new Padding(3, 4, 3, 4),
    };
    private readonly TextBox _password = Tema.BuatKotakTeks(sandi: true);
    private readonly TextBox _ulangi = Tema.BuatKotakTeks(sandi: true);

    public DialogPengguna(KonteksAplikasi konteks, Pengguna? ubah = null)
        : base(ubah is null ? "Tambah pengguna" : "Ubah pengguna", new Size(420, ubah is null ? 480 : 350), "Simpan", "Batal")
    {
        ArgumentNullException.ThrowIfNull(konteks);
        _konteks = konteks;
        _ubah = ubah;

        foreach (var p in _daftarPeran) _peran.Items.Add(Tema.NamaPeran(p));
        _username.MaxLength = 30;
        _nama.MaxLength = 80;
        _password.MaxLength = 128;
        _ulangi.MaxLength = 128;

        var tata = Tema.BuatTataVertikal();
        Tema.TambahBaris(tata, Tema.BuatLabel("Username (huruf kecil, angka, _ dan .)"));
        Tema.TambahBaris(tata, _username);
        Tema.TambahBaris(tata, Tema.BuatLabel("Nama"));
        Tema.TambahBaris(tata, _nama);
        Tema.TambahBaris(tata, Tema.BuatLabel("Peran"));
        Tema.TambahBaris(tata, _peran);

        if (ubah is null)
        {
            Tema.TambahBaris(tata, Tema.BuatLabel("Password"));
            Tema.TambahBaris(tata, _password);
            Tema.TambahBaris(tata, Tema.BuatLabel("Ulangi password"));
            Tema.TambahBaris(tata, _ulangi);
            var petunjuk = Tema.BuatLabel("Minimal 8 karakter, memuat huruf dan angka.", sekunder: true);
            petunjuk.Font = Tema.Kecil;
            Tema.TambahBaris(tata, petunjuk);
            _peran.SelectedIndex = Array.IndexOf(_daftarPeran, Peran.Petugas);
        }
        else
        {
            _username.Text = ubah.Username;
            _username.Enabled = false;
            _nama.Text = ubah.Nama;
            _peran.SelectedIndex = Array.IndexOf(_daftarPeran, ubah.Peran);
            if (EDiriSendiri)
            {
                _peran.Enabled = false;
                var info = Tema.BuatLabel("Anda tidak dapat mengubah peran akun sendiri.", sekunder: true);
                info.Font = Tema.Kecil;
                Tema.TambahBaris(tata, info);
            }
        }

        // Urutan Tab: username, nama, peran, password, ulangi.
        _username.TabIndex = 0;
        _nama.TabIndex = 1;
        _peran.TabIndex = 2;
        _password.TabIndex = 3;
        _ulangi.TabIndex = 4;

        Isi.Controls.Add(tata);
        Shown += (_, _) => (_ubah is null ? _username : _nama).Focus();
    }

    private bool EDiriSendiri => _ubah is not null && _konteks.PenggunaAktif?.Id == _ubah.Id;

    private Peran PeranTerpilih => _daftarPeran[Math.Max(0, _peran.SelectedIndex)];

    protected override bool Validasi()
    {
        if (_ubah is null && string.IsNullOrWhiteSpace(_username.Text))
            return Tolak("Username wajib diisi.", _username);
        string nama = _nama.Text.Trim();
        if (nama.Length is 0 or > 80) return Tolak("Nama wajib diisi (maksimal 80 karakter).", _nama);
        if (_peran.SelectedIndex < 0) return Tolak("Pilih peran.", _peran);
        if (_ubah is null)
        {
            string? galat = PasswordHasher.ValidasiPassword(_password.Text);
            if (galat is not null) return Tolak(galat, _password);
            if (_password.Text != _ulangi.Text) return Tolak("Ulangi password tidak sama.", _ulangi);
        }
        return true;
    }

    private bool Tolak(string pesan, Control fokus)
    {
        TampilkanGalat(pesan);
        fokus.Focus();
        return false;
    }

    protected override async Task<bool> ProsesOkAsync()
    {
        try
        {
            if (_ubah is null)
            {
                var hasil = await _konteks.Akun.BuatPenggunaAsync(_username.Text.Trim(), _nama.Text.Trim(), PeranTerpilih, _password.Text);
                if (hasil.Berhasil) return true;
                TampilkanGalat(hasil.Pesan ?? "Gagal membuat pengguna.");
                return false;
            }

            var repo = _konteks.Db.Pengguna;
            var segar = await repo.AmbilAsync(_ubah.Id);
            if (segar is null)
            {
                TampilkanGalat("Pengguna sudah tidak ada.");
                return false;
            }
            if (EDiriSendiri && PeranTerpilih != segar.Peran)
            {
                TampilkanGalat("Anda tidak dapat mengubah peran akun sendiri.");
                return false;
            }

            string nama = _nama.Text.Trim();
            if (PeranTerpilih == segar.Peran)
            {
                segar.Nama = nama;
            }
            else
            {
                // Peran adalah sifat subclass: buat objek baru dengan Id yang sama.
                segar = Pengguna.Buat(segar.Id, segar.Username, nama, PeranTerpilih, HashTidakDipakai, segar.Aktif);
            }
            await repo.SimpanAsync(segar);
            return true;
        }
        catch (ArgumentException ex)
        {
            TampilkanGalat(PesanBersih(ex));
            return false;
        }
    }
}
