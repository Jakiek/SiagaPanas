using System.Security.Cryptography;
using System.Text;

namespace SiagaPanas.Core.Keamanan;

/// <summary>
/// Hash password PBKDF2-HMAC-SHA256 (100.000 iterasi, salt 16 byte, hash 32 byte).
/// Format: pbkdf2-sha256$100000$&lt;salt base64&gt;$&lt;hash base64&gt;.
/// </summary>
public static class PasswordHasher
{
    public const string Awalan = "pbkdf2-sha256";
    public const int Iterasi = 100_000;
    public const int UkuranSalt = 16;
    public const int UkuranHash = 32;
    private const int IterasiMaksimal = 1_000_000; // cegah string rusak memicu perhitungan sangat lama

    // UTF-8 tanpa BOM, tanpa melempar pada surrogate yatim (diganti U+FFFD): password apa pun tidak membuat Buat/Verifikasi melempar.
    // Seed dan skrip database/alat/buat_hash.py memakai UTF-8 yang sama untuk teks valid.
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false);

    public static string Buat(string password)
    {
        ArgumentNullException.ThrowIfNull(password);
        byte[] salt = RandomNumberGenerator.GetBytes(UkuranSalt);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(Utf8.GetBytes(password), salt, Iterasi, HashAlgorithmName.SHA256, UkuranHash);
        return $"{Awalan}${Iterasi}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    /// <summary>
    /// True jika password cocok. String tersimpan yang rusak mengembalikan false (tidak melempar): iterasi harus 1..1.000.000,
    /// salt tepat 16 byte, hash tepat 32 byte.
    /// </summary>
    public static bool Verifikasi(string password, string tersimpan)
    {
        if (password is null || tersimpan is null) return false;
        string[] bagian = tersimpan.Split('$');
        if (bagian.Length != 4 || bagian[0] != Awalan) return false;
        if (!int.TryParse(bagian[1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int iterasi)
            || iterasi < 1 || iterasi > IterasiMaksimal) return false;

        byte[] salt, harapan;
        try
        {
            salt = Convert.FromBase64String(bagian[2]);
            harapan = Convert.FromBase64String(bagian[3]);
        }
        catch (FormatException)
        {
            return false;
        }
        if (salt.Length != UkuranSalt || harapan.Length != UkuranHash) return false;

        byte[] hitung = Rfc2898DeriveBytes.Pbkdf2(Utf8.GetBytes(password), salt, iterasi, HashAlgorithmName.SHA256, UkuranHash);
        return CryptographicOperations.FixedTimeEquals(hitung, harapan);
    }

    /// <summary>Aturan password baru: minimal 8 karakter, memuat huruf dan angka. Null jika valid, selain itu pesan galat.</summary>
    public static string? ValidasiPassword(string? password)
    {
        if (password is null || password.Length < 8) return "Password minimal 8 karakter.";
        if (!password.Any(char.IsLetter)) return "Password harus memuat huruf.";
        if (!password.Any(char.IsDigit)) return "Password harus memuat angka.";
        return null;
    }
}
