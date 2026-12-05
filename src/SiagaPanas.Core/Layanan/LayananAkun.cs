using SiagaPanas.Core.Keamanan;
using SiagaPanas.Core.Kontrak;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Layanan;

public enum AlasanGagalMasuk { TidakAda, TidakDitemukan, PasswordSalah, Nonaktif }

public record HasilMasuk(Pengguna? Pengguna, AlasanGagalMasuk Alasan)
{
    public bool Berhasil => Pengguna is not null;

    /// <summary>Pesan untuk UI: tidak membedakan username tak dikenal dan password salah (mencegah enumerasi akun).</summary>
    public string? PesanUntukPengguna => Alasan switch
    {
        AlasanGagalMasuk.TidakAda => null,
        AlasanGagalMasuk.Nonaktif => "Akun dinonaktifkan. Hubungi admin.",
        _ => "Username atau password salah.",
    };
}

/// <summary>Hasil operasi akun; Pesan berisi alasan jika gagal. Id terisi saat membuat pengguna.</summary>
public record HasilAkun(bool Berhasil, string? Pesan = null, int? Id = null);

public sealed class LayananAkun(IRepositoriPengguna repo)
{
    // Hash palsu agar waktu respons username tak dikenal mirip username dikenal.
    private static readonly Lazy<string> HashPalsu = new(() => PasswordHasher.Buat("tidak-dipakai-1"));

    private readonly IRepositoriPengguna _repo = repo ?? throw new ArgumentNullException(nameof(repo));

    public async Task<HasilMasuk> MasukAsync(string username, string password, CancellationToken ct = default)
    {
        string nama = (username ?? "").Trim().ToLowerInvariant();
        password ??= "";
        var pengguna = nama.Length == 0 ? null : await _repo.CariUsernameAsync(nama, ct);
        if (pengguna is null)
        {
            _ = PasswordHasher.Verifikasi(password, HashPalsu.Value);
            return new HasilMasuk(null, AlasanGagalMasuk.TidakDitemukan);
        }
        if (!pengguna.VerifikasiPassword(password)) return new HasilMasuk(null, AlasanGagalMasuk.PasswordSalah);
        // Status nonaktif baru terungkap setelah password benar.
        if (!pengguna.Aktif) return new HasilMasuk(null, AlasanGagalMasuk.Nonaktif);
        return new HasilMasuk(pengguna, AlasanGagalMasuk.TidakAda);
    }

    /// <summary>Pengguna mengubah password sendiri: password lama harus benar, baru lolos aturan.</summary>
    public async Task<HasilAkun> UbahPasswordAsync(int penggunaId, string passwordLama, string passwordBaru, CancellationToken ct = default)
    {
        var pengguna = await _repo.AmbilAsync(penggunaId, ct);
        if (pengguna is null) return new HasilAkun(false, "Pengguna tidak ditemukan.");
        if (!pengguna.VerifikasiPassword(passwordLama ?? "")) return new HasilAkun(false, "Password lama salah.");
        return await SetPasswordAsync(pengguna, passwordBaru, ct);
    }

    /// <summary>Admin mengatur ulang password pengguna lain (tanpa password lama).</summary>
    public async Task<HasilAkun> ResetPasswordAsync(int penggunaId, string passwordBaru, CancellationToken ct = default)
    {
        var pengguna = await _repo.AmbilAsync(penggunaId, ct);
        return pengguna is null ? new HasilAkun(false, "Pengguna tidak ditemukan.") : await SetPasswordAsync(pengguna, passwordBaru, ct);
    }

    public async Task<HasilAkun> BuatPenggunaAsync(string username, string nama, Peran peran, string password, CancellationToken ct = default)
    {
        string? galat = PasswordHasher.ValidasiPassword(password);
        if (galat is not null) return new HasilAkun(false, galat);
        string kunci = (username ?? "").Trim();
        try
        {
            if (await _repo.CariUsernameAsync(kunci, ct) is not null) return new HasilAkun(false, "Username sudah dipakai.");
            var baru = Pengguna.Buat(0, kunci, nama ?? "", peran, PasswordHasher.Buat(password), aktif: true);
            int id = await _repo.SimpanDenganPasswordAsync(baru, password, ct);
            return new HasilAkun(true, null, id);
        }
        catch (ArgumentException ex)
        {
            return new HasilAkun(false, PesanTanpaParameter(ex));
        }
    }

    /// <summary>ArgumentException menambahkan " (Parameter 'x')" ke pesan; dibuang agar aman tampil di UI.</summary>
    private static string PesanTanpaParameter(ArgumentException ex) => ex.Message.Split(" (Parameter", 2)[0];

    private async Task<HasilAkun> SetPasswordAsync(Pengguna pengguna, string passwordBaru, CancellationToken ct)
    {
        string? galat = PasswordHasher.ValidasiPassword(passwordBaru);
        if (galat is not null) return new HasilAkun(false, galat);
        await _repo.SimpanDenganPasswordAsync(pengguna, passwordBaru, ct);
        return new HasilAkun(true, null, pengguna.Id);
    }
}
