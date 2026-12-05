namespace SiagaPanas.Core.Model;

/// <summary>
/// Kegiatan terjadwal di sebuah lokasi. Validasi ada di setter dan konstruktor.
/// <para>
/// Kesepadanan dengan database (docs/kontrak-domain.md): <c>JumlahPeserta</c> di model adalah <c>int?</c> (null atau ≥ 1);
/// Data layer memetakan kolom DB 0 ↔ null (0 di DB berarti "tidak diisi"). Pasangan <c>JenisOlahraga</c>/<c>ProfilPeserta</c>
/// dinormalkan agar CHECK DB (keduanya null atau keduanya terisi) selalu terpenuhi: jenis terisi dengan profil kosong
/// → profil <c>BelumTerlatih</c> (bawaan konservatif); jenis kosong → profil dikosongkan.
/// Waktu adalah waktu dinding WIB; <c>DateTimeKind.Utc</c> ditolak.
/// </para>
/// </summary>
public class Kegiatan
{
    private string _nama = "";
    private DateTime _mulai;
    private DateTime _selesai;
    private int? _jumlahPeserta;
    private JenisOlahraga? _jenisOlahraga;
    private ProfilPeserta? _profilPeserta;

    public const int DurasiMaksimalJam = 12;

    public int Id { get; set; }
    public int LokasiId { get; set; }
    public Intensitas Intensitas { get; set; }
    public bool LuarRuang { get; set; }
    public StatusKegiatan Status { get; set; }

    /// <summary>Jenis olahraga; null = bukan kegiatan olahraga (profil peserta ikut dikosongkan). Mengisi jenis tanpa profil mengisi profil BelumTerlatih.</summary>
    public JenisOlahraga? JenisOlahraga
    {
        get => _jenisOlahraga;
        set
        {
            _jenisOlahraga = value;
            _profilPeserta = value is null ? null : _profilPeserta ?? Model.ProfilPeserta.BelumTerlatih;
        }
    }

    /// <summary>Profil peserta; selalu null jika bukan olahraga, dan tidak pernah null jika olahraga. Menyetel null pada olahraga = BelumTerlatih.</summary>
    public ProfilPeserta? ProfilPeserta
    {
        get => _profilPeserta;
        set => _profilPeserta = _jenisOlahraga is null ? null : value ?? Model.ProfilPeserta.BelumTerlatih;
    }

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

    /// <summary>Mengatur Mulai dan Selesai sekaligus: Selesai harus setelah Mulai, durasi paling lama 12 jam, dan Kind bukan Utc.</summary>
    public void AturWaktu(DateTime mulai, DateTime selesai)
    {
        WaktuWib.PastikanLokal(mulai, nameof(mulai));
        WaktuWib.PastikanLokal(selesai, nameof(selesai));
        if (selesai <= mulai) throw new ArgumentException("Selesai harus setelah Mulai.", nameof(selesai));
        if (selesai - mulai > TimeSpan.FromHours(DurasiMaksimalJam))
            throw new ArgumentException($"Durasi kegiatan paling lama {DurasiMaksimalJam} jam.", nameof(selesai));
        _mulai = mulai;
        _selesai = selesai;
    }
}
