using SiagaPanas.Core.Keamanan;
using SiagaPanas.Core.Kontrak;
using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Tests;

public class LayananAkunTests
{
    private sealed class RepoPenggunaPalsu : IRepositoriPengguna
    {
        private readonly List<Pengguna> _daftar = [];
        private int _id = 10;
        public int SimpanDenganPassword;
        public int SimpanBiasa;

        public void Tambah(string username, string password, Peran peran = Peran.Petugas, bool aktif = true) =>
            _daftar.Add(Pengguna.Buat(++_id, username, "Nama " + username, peran, PasswordHasher.Buat(password), aktif));

        public Task<IReadOnlyList<Pengguna>> SemuaAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Pengguna>>(_daftar.ToList());
        public Task<Pengguna?> AmbilAsync(int id, CancellationToken ct = default) => Task.FromResult(_daftar.FirstOrDefault(p => p.Id == id));
        // Id 0 = INSERT dengan hash tersimpan di objek (jalur Pengguna.Baru); selain itu UPDATE tanpa mengubah hash.
        public Task<int> SimpanAsync(Pengguna e, CancellationToken ct = default)
        {
            SimpanBiasa++;
            int id = e.Id == 0 ? ++_id : e.Id;
            _daftar.RemoveAll(x => x.Id == id);
            _daftar.Add(Pengguna.Buat(id, e.Username, e.Nama, e.Peran, e.AmbilHashUntukPenyimpanan(), e.Aktif));
            return Task.FromResult(id);
        }
        public Task HapusAsync(int id, CancellationToken ct = default) => Task.CompletedTask;
        public Task<Pengguna?> CariUsernameAsync(string username, CancellationToken ct = default) =>
            Task.FromResult(_daftar.FirstOrDefault(p => p.Username == username));
        public Task<int> SimpanDenganPasswordAsync(Pengguna p, string baru, CancellationToken ct = default)
        {
            SimpanDenganPassword++;
            _daftar.RemoveAll(x => x.Username == p.Username);
            int id = p.Id == 0 ? ++_id : p.Id;
            _daftar.Add(Pengguna.Buat(id, p.Username, p.Nama, p.Peran, PasswordHasher.Buat(baru), p.Aktif));
            return Task.FromResult(id);
        }
    }

    private static (LayananAkun, RepoPenggunaPalsu) Buat()
    {
        var repo = new RepoPenggunaPalsu();
        repo.Tambah("petugas", "Petugas#2026");
        repo.Tambah("nonaktif", "Nonaktif#2026", aktif: false);
        return (new LayananAkun(repo), repo);
    }

    [Fact]
    public async Task Masuk_Berhasil_UsernameDinormalisasi()
    {
        var (l, _) = Buat();
        var h = await l.MasukAsync("  Petugas ", "Petugas#2026");
        Assert.True(h.Berhasil);
        Assert.Equal(Peran.Petugas, h.Pengguna!.Peran);
        Assert.Null(h.PesanUntukPengguna);
    }

    [Fact]
    public async Task Masuk_TidakDitemukanDanPasswordSalah_PesanSamaGenerik()
    {
        var (l, _) = Buat();
        var a = await l.MasukAsync("tidakada", "apa-saja1");
        var b = await l.MasukAsync("petugas", "salah-1234");
        Assert.Equal(AlasanGagalMasuk.TidakDitemukan, a.Alasan);
        Assert.Equal(AlasanGagalMasuk.PasswordSalah, b.Alasan);
        Assert.False(a.Berhasil || b.Berhasil);
        Assert.Equal("Username atau password salah.", a.PesanUntukPengguna);
        Assert.Equal(a.PesanUntukPengguna, b.PesanUntukPengguna);
        Assert.Equal(AlasanGagalMasuk.TidakDitemukan, (await l.MasukAsync("", "x")).Alasan);
    }

    [Fact]
    public async Task Masuk_Nonaktif_HanyaTerungkapJikaPasswordBenar()
    {
        var (l, _) = Buat();
        var benar = await l.MasukAsync("nonaktif", "Nonaktif#2026");
        Assert.Equal(AlasanGagalMasuk.Nonaktif, benar.Alasan);
        Assert.False(benar.Berhasil);
        Assert.Contains("nonaktif", benar.PesanUntukPengguna);
        var salah = await l.MasukAsync("nonaktif", "salah-1234");
        Assert.Equal(AlasanGagalMasuk.PasswordSalah, salah.Alasan);
    }

    [Fact]
    public async Task UbahPassword_SemuaHasil()
    {
        var (l, repo) = Buat();
        int id = (await repo.CariUsernameAsync("petugas"))!.Id;

        Assert.False((await l.UbahPasswordAsync(999, "x", "BaruBaru1")).Berhasil);
        Assert.Equal("Password lama salah.", (await l.UbahPasswordAsync(id, "salah", "BaruBaru1")).Pesan);
        Assert.Equal("Password minimal 8 karakter.", (await l.UbahPasswordAsync(id, "Petugas#2026", "pendek1")).Pesan);
        Assert.Equal(0, repo.SimpanDenganPassword);

        Assert.True((await l.UbahPasswordAsync(id, "Petugas#2026", "BaruBaru1")).Berhasil);
        Assert.True((await l.MasukAsync("petugas", "BaruBaru1")).Berhasil);
        Assert.False((await l.MasukAsync("petugas", "Petugas#2026")).Berhasil);
    }

    [Fact]
    public async Task ResetPassword_TanpaPasswordLama()
    {
        var (l, repo) = Buat();
        int id = (await repo.CariUsernameAsync("petugas"))!.Id;
        Assert.True((await l.ResetPasswordAsync(id, "Reset1234")).Berhasil);
        Assert.True((await l.MasukAsync("petugas", "Reset1234")).Berhasil);
        Assert.False((await l.ResetPasswordAsync(id, "lemah")).Berhasil);
    }

    [Fact]
    public async Task BuatPengguna_Valid_DuplikatDanMasukan()
    {
        var (l, repo) = Buat();
        var ok = await l.BuatPenggunaAsync("budi.s", "Budi Santoso", Peran.Admin, "Rahasia123");
        Assert.True(ok.Berhasil);
        Assert.NotNull(ok.Id);
        Assert.True(ok.Id > 0);
        Assert.Equal(1, repo.SimpanBiasa);          // jalur INSERT: Pengguna.Baru + SimpanAsync
        Assert.Equal(0, repo.SimpanDenganPassword); // bukan jalur ubah password
        var masuk = await l.MasukAsync("budi.s", "Rahasia123");
        Assert.True(masuk.Berhasil);
        Assert.Equal(Peran.Admin, masuk.Pengguna!.Peran);

        Assert.Equal("Username sudah dipakai.", (await l.BuatPenggunaAsync("petugas", "Dobel", Peran.Petugas, "Rahasia123")).Pesan);
        Assert.Equal("Password harus memuat angka.", (await l.BuatPenggunaAsync("baru1", "Baru", Peran.Petugas, "TanpaAngka")).Pesan);
        var jelek = await l.BuatPenggunaAsync("HURUF BESAR", "Baru", Peran.Petugas, "Rahasia123");
        Assert.False(jelek.Berhasil);
        Assert.DoesNotContain("Parameter", jelek.Pesan);
        Assert.False((await l.BuatPenggunaAsync("ok.user", "  ", Peran.Petugas, "Rahasia123")).Berhasil);
    }
}
