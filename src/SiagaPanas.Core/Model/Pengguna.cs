using SiagaPanas.Core.Keamanan;

namespace SiagaPanas.Core.Model;

/// <summary>
/// Pengguna aplikasi. Hak akses dan menu ditentukan subclass (polimorfisme). Aturan username
/// <c>^[a-z0-9_.]{3,30}$</c> sama dengan CHECK <c>pengguna.username</c> di database.
/// </summary>
public abstract class Pengguna
{
    private string _username = "";
    private string _nama = "";

    /// <summary>Hash tersimpan (format PasswordHasher); hanya bisa dibaca subclass dan dipakai internal.</summary>
    protected string HashPassword { get; }

    public int Id { get; set; }
    public bool Aktif { get; set; }
    public abstract Peran Peran { get; }

    public string Username
    {
        get => _username;
        set => _username = CekUsername(value);
    }

    public string Nama
    {
        get => _nama;
        set => _nama = CekNama(value);
    }

    protected Pengguna(int id, string username, string nama, string hashPassword, bool aktif)
    {
        if (string.IsNullOrWhiteSpace(hashPassword))
            throw new ArgumentException("Hash password wajib diisi.", nameof(hashPassword));
        Id = id;
        Username = username;
        Nama = nama;
        HashPassword = hashPassword;
        Aktif = aktif;
    }

    public bool VerifikasiPassword(string password) => PasswordHasher.Verifikasi(password, HashPassword);

    /// <summary>
    /// Hash tersimpan (format PasswordHasher) untuk ditulis ke <c>pengguna.password_hash</c>. Hanya untuk Data layer
    /// (InternalsVisibleTo); jangan ditampilkan atau dicatat.
    /// </summary>
    internal string AmbilHashUntukPenyimpanan() => HashPassword;

    public abstract bool BolehMengelolaPengguna();
    public abstract bool BolehMengubahLokasi();

    /// <summary>Halaman yang tampil di menu; bawaan: semua halaman.</summary>
    public virtual IReadOnlyList<HalamanId> MenuTersedia() => Enum.GetValues<HalamanId>();

    /// <summary>Pabrik: membuat subclass sesuai peran. Hash harus sudah berformat PasswordHasher.</summary>
    public static Pengguna Buat(int id, string username, string nama, Peran peran, string hashPassword, bool aktif) => peran switch
    {
        Peran.Admin => new Admin(id, username, nama, hashPassword, aktif),
        Peran.Petugas => new Petugas(id, username, nama, hashPassword, aktif),
        _ => throw new ArgumentException($"Peran tidak dikenal: {peran}.", nameof(peran)),
    };

    /// <summary>
    /// Pengguna baru (Id 0, aktif) dari password polos: password divalidasi dengan <see cref="PasswordHasher.ValidasiPassword"/>
    /// (ArgumentException dengan pesan aturan itu jika gagal), lalu di-hash. Inilah jalur INSERT:
    /// <c>IRepositoriPengguna.SimpanAsync</c> dengan Id == 0 menyimpan hash dari objek ini (<see cref="AmbilHashUntukPenyimpanan"/>).
    /// </summary>
    public static Pengguna Baru(string username, string nama, Peran peran, string passwordPlain)
    {
        string? galat = PasswordHasher.ValidasiPassword(passwordPlain);
        if (galat is not null) throw new ArgumentException(galat, nameof(passwordPlain));
        return Buat(0, username, nama, peran, PasswordHasher.Buat(passwordPlain), aktif: true);
    }

    private static string CekUsername(string? username)
    {
        if (username is null || username.Length is < 3 or > 30)
            throw new ArgumentException("Username 3–30 karakter.", nameof(username));
        foreach (char c in username)
            if (!(c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_' or '.'))
                throw new ArgumentException("Username hanya boleh huruf kecil a–z, angka, '_' dan '.'.", nameof(username));
        return username;
    }

    private static string CekNama(string? nama)
    {
        string? potong = nama?.Trim();
        if (string.IsNullOrEmpty(potong) || potong.Length > 80)
            throw new ArgumentException("Nama pengguna 1–80 karakter.", nameof(nama));
        return potong;
    }
}

/// <summary>Akses penuh: kelola pengguna, ubah lokasi, semua halaman.</summary>
public sealed class Admin : Pengguna
{
    internal Admin(int id, string username, string nama, string hashPassword, bool aktif)
        : base(id, username, nama, hashPassword, aktif) { }

    public override Peran Peran => Peran.Admin;
    public override bool BolehMengelolaPengguna() => true;
    public override bool BolehMengubahLokasi() => true;
}

/// <summary>Petugas lapangan: lihat lokasi, tanpa halaman Laporan.</summary>
public sealed class Petugas : Pengguna
{
    internal Petugas(int id, string username, string nama, string hashPassword, bool aktif)
        : base(id, username, nama, hashPassword, aktif) { }

    public override Peran Peran => Peran.Petugas;
    public override bool BolehMengelolaPengguna() => false;
    public override bool BolehMengubahLokasi() => false;

    public override IReadOnlyList<HalamanId> MenuTersedia() =>
        base.MenuTersedia().Where(h => h != HalamanId.Laporan).ToList();
}
