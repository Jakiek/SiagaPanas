using SiagaPanas.Core.Model;
using SiagaPanas.Data;

namespace SiagaPanas.App.Ui.Halaman.Jelajah;

/// <summary>Dialog kecil: simpan sebuah kota dari peringkat Jelajah Kota sebagai lokasi baru (jenis + nama; koordinat dari kota).</summary>
public sealed class DialogTambahDariKota : DialogBasis
{
    private readonly KonteksAplikasi _konteks;
    private readonly KotaReferensi _kota;
    private readonly JenisLokasi[] _daftarJenis = Enum.GetValues<JenisLokasi>();
    private readonly ComboBox _jenis = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Font = Tema.Dasar,
        Anchor = AnchorStyles.Left | AnchorStyles.Right,
        Margin = new Padding(3, 4, 3, 4),
    };
    private readonly TextBox _nama = Tema.BuatKotakTeks();

    /// <summary>Nama lokasi yang tersimpan (terisi setelah OK).</summary>
    public string? NamaDisimpan { get; private set; }

    public DialogTambahDariKota(KonteksAplikasi konteks, KotaReferensi kota)
        : base("Tambah sebagai lokasi", new Size(440, 330), "Simpan", "Batal")
    {
        ArgumentNullException.ThrowIfNull(konteks);
        ArgumentNullException.ThrowIfNull(kota);
        _konteks = konteks;
        _kota = kota;

        foreach (var j in _daftarJenis) _jenis.Items.Add(Tema.NamaJenisLokasi(j));
        _jenis.SelectedIndex = 0;
        _nama.MaxLength = 80;
        _nama.Text = $"{kota.Nama} (pusat kota)";
        _jenis.TabIndex = 0;
        _nama.TabIndex = 1;

        var info = Tema.BuatLabel(
            $"Koordinat pusat {kota.Nama}, {kota.Provinsi}: {kota.Koordinat.Lat.ToString("0.0000", Tema.Budaya)}, {kota.Koordinat.Lon.ToString("0.0000", Tema.Budaya)}. " +
            "Kelompok rentan dan alamat dapat dilengkapi di menu Lokasi Saya.", sekunder: true);
        info.Font = Tema.Kecil;
        info.MaximumSize = new Size(380, 0);

        var tata = Tema.BuatTataVertikal();
        Tema.TambahBaris(tata, Tema.BuatLabel("Jenis lokasi", tebal: true));
        Tema.TambahBaris(tata, _jenis);
        Tema.TambahBaris(tata, Tema.BuatLabel("Nama lokasi", tebal: true));
        Tema.TambahBaris(tata, _nama);
        Tema.TambahBaris(tata, info);
        Isi.Controls.Add(tata);
        Shown += (_, _) =>
        {
            _nama.Focus();
            _nama.SelectAll();
        };
    }

    protected override bool Validasi()
    {
        string nama = _nama.Text.Trim();
        if (nama.Length is 0 or > 80)
        {
            TampilkanGalat("Nama lokasi wajib diisi (maksimal 80 karakter).");
            _nama.Focus();
            return false;
        }
        if (_jenis.SelectedIndex < 0)
        {
            TampilkanGalat("Pilih jenis lokasi.");
            _jenis.Focus();
            return false;
        }
        return true;
    }

    protected override async Task<bool> ProsesOkAsync()
    {
        string nama = _nama.Text.Trim();
        try
        {
            var lokasi = Lokasi.Buat(_daftarJenis[_jenis.SelectedIndex], 0, nama, _kota.Koordinat, $"{_kota.Nama}, {_kota.Provinsi}");
            await _konteks.Db.Lokasi.SimpanAsync(lokasi);
            NamaDisimpan = nama;
            return true;
        }
        catch (ArgumentException ex)
        {
            TampilkanGalat(PesanBersih(ex));
            return false;
        }
        catch (GalatDataException ex)
        {
            TampilkanGalat(ex.Message); // pesan lapisan data sudah berbahasa Indonesia
            return false;
        }
    }
}
