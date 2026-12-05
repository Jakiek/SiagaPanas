using SiagaPanas.Core.Keamanan;

namespace SiagaPanas.Tests;

public class PasswordHasherTests
{
    [Fact]
    public void RoundTrip_PasswordBenar_Lolos()
    {
        string hash = PasswordHasher.Buat("SiagaPanas#2026");
        Assert.True(PasswordHasher.Verifikasi("SiagaPanas#2026", hash));
    }

    [Theory]
    [InlineData("siagapanas#2026")]
    [InlineData("SiagaPanas#2026 ")]
    [InlineData("")]
    public void PasswordSalah_Gagal(string salah) =>
        Assert.False(PasswordHasher.Verifikasi(salah, PasswordHasher.Buat("SiagaPanas#2026")));

    [Fact]
    public void Format_SesuaiKontrak()
    {
        string[] bagian = PasswordHasher.Buat("abc12345").Split('$');
        Assert.Equal(4, bagian.Length);
        Assert.Equal("pbkdf2-sha256", bagian[0]);
        Assert.Equal("100000", bagian[1]);
        Assert.Equal(16, Convert.FromBase64String(bagian[2]).Length);
        Assert.Equal(32, Convert.FromBase64String(bagian[3]).Length);
    }

    [Fact]
    public void PasswordSama_SaltBeda_StringBeda_KeduanyaVerifikasi()
    {
        string a = PasswordHasher.Buat("abc12345");
        string b = PasswordHasher.Buat("abc12345");
        Assert.NotEqual(a, b);
        Assert.True(PasswordHasher.Verifikasi("abc12345", a));
        Assert.True(PasswordHasher.Verifikasi("abc12345", b));
    }

    [Fact]
    public void Verifikasi_Deterministik_VektorTetap()
    {
        // Hash yang dibuat dengan parameter sama harus selalu bisa diverifikasi (mencegah perubahan algoritma diam-diam).
        string salt = Convert.ToBase64String(new byte[16]);
        string hash = Convert.ToBase64String(System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(
            "rahasia123", new byte[16], 100_000, System.Security.Cryptography.HashAlgorithmName.SHA256, 32));
        Assert.True(PasswordHasher.Verifikasi("rahasia123", $"pbkdf2-sha256$100000${salt}${hash}"));
        Assert.False(PasswordHasher.Verifikasi("rahasia124", $"pbkdf2-sha256$100000${salt}${hash}"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("bukan-hash")]
    [InlineData("pbkdf2-sha256$100000$AAAA")]                     // kurang bagian
    [InlineData("pbkdf2-sha256$100000$AAAA$BBBB$CCCC")]           // kelebihan bagian
    [InlineData("md5$100000$AAAA$BBBB")]                          // awalan salah
    [InlineData("pbkdf2-sha256$abc$AAAA$BBBB")]                   // iterasi bukan angka
    [InlineData("pbkdf2-sha256$0$AAAA$BBBB")]                     // iterasi nol
    [InlineData("pbkdf2-sha256$-5$AAAA$BBBB")]                    // iterasi negatif
    [InlineData("pbkdf2-sha256$999999999$AAAA$BBBB")]             // iterasi absurd
    [InlineData("pbkdf2-sha256$100000$!!!$BBBB")]                 // salt bukan base64
    [InlineData("pbkdf2-sha256$100000$AAAA$***")]                 // hash bukan base64
    [InlineData("pbkdf2-sha256$100000$$BBBB")]                    // salt kosong
    [InlineData("pbkdf2-sha256$100000$AAAA$")]                    // hash kosong
    public void StringTersimpanRusak_FalseTanpaMelempar(string rusak) =>
        Assert.False(PasswordHasher.Verifikasi("apa saja", rusak));

    [Fact]
    public void Null_FalseTanpaMelempar()
    {
        Assert.False(PasswordHasher.Verifikasi(null!, PasswordHasher.Buat("abc12345")));
        Assert.False(PasswordHasher.Verifikasi("abc12345", null!));
    }

    [Fact]
    public void Buat_Null_Melempar() => Assert.Throws<ArgumentNullException>(() => PasswordHasher.Buat(null!));

    [Theory]
    [InlineData("abcd1234", true)]
    [InlineData("Abc12345!", true)]
    [InlineData("abc1234", false)]        // 7 karakter
    [InlineData("abcdefgh", false)]       // tanpa angka
    [InlineData("12345678", false)]       // tanpa huruf
    [InlineData("!!!!!!!!", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void ValidasiPassword_Aturan(string? password, bool valid)
    {
        string? galat = PasswordHasher.ValidasiPassword(password);
        Assert.Equal(valid, galat is null);
        if (!valid) Assert.False(string.IsNullOrWhiteSpace(galat));
    }
}
