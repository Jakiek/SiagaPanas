namespace SiagaPanas.Core.Model;

/// <summary>Kegiatan terjadwal di sebuah lokasi. Validasi ada di setter dan konstruktor.</summary>
public class Kegiatan
{
    private string _nama = "";
    private DateTime _mulai;
    private DateTime _selesai;
    private int? _jumlahPeserta;

    public const int DurasiMaksimalJam = 12;

    public int Id { get; set; }
    public int LokasiId { get; set; }
    public Intensitas Intensitas { get; set; }
    public bool LuarRuang { get; set; }
    public JenisOlahraga? JenisOlahraga { get; set; }
    public ProfilPeserta? ProfilPeserta { get; set; }
    public StatusKegiatan Status { get; set; }

    public string Nama
    {
        get => _nama;
        set
        {
            string? potong = value?.Trim();
            _nama = string.IsNullOrEmpty(potong) || potong.Length > 100
                ? throw new ArgumentException("Nama kegiatan 1–100 karakter.", nameof(value))
                : potong;
        }
    }

    public DateTime Mulai => _mulai;
    public DateTime Selesai => _selesai;

    public int? JumlahPeserta
    {
        get => _jumlahPeserta;
        set => _jumlahPeserta = value is < 1
            ? throw new ArgumentOutOfRangeException(nameof(value), "Jumlah peserta minimal 1.")
            : value;
    }

    /// <summary>Kegiatan olahraga = jenis olahraga terisi; dinilai dengan WBGT.</summary>
    public bool AdalahOlahraga => JenisOlahraga is not null;

    /// <summary>Durasi dibulatkan ke atas per jam.</summary>
    public int DurasiJam => (int)Math.Ceiling((_selesai - _mulai).TotalHours);

    public Kegiatan(int id, int lokasiId, string nama, DateTime mulai, DateTime selesai, Intensitas intensitas,
        bool luarRuang, JenisOlahraga? jenisOlahraga = null, ProfilPeserta? profilPeserta = null,
        int? jumlahPeserta = null, StatusKegiatan status = StatusKegiatan.Terjadwal)
    {
        Id = id;
        LokasiId = lokasiId;
        Nama = nama;
        AturWaktu(mulai, selesai);
        Intensitas = intensitas;
        LuarRuang = luarRuang;
        JenisOlahraga = jenisOlahraga;
        ProfilPeserta = profilPeserta;
        JumlahPeserta = jumlahPeserta;
        Status = status;
    }

    /// <summary>Mengatur Mulai dan Selesai sekaligus: Selesai harus setelah Mulai dan durasi paling lama 12 jam.</summary>
    public void AturWaktu(DateTime mulai, DateTime selesai)
    {
        if (selesai <= mulai) throw new ArgumentException("Selesai harus setelah Mulai.", nameof(selesai));
        if (selesai - mulai > TimeSpan.FromHours(DurasiMaksimalJam))
            throw new ArgumentException($"Durasi kegiatan paling lama {DurasiMaksimalJam} jam.", nameof(selesai));
        _mulai = mulai;
        _selesai = selesai;
    }
}
