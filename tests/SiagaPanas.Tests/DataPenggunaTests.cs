using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Model;
using SiagaPanas.Data;

namespace SiagaPanas.Tests;

public class DataPenggunaTests
{
    [FaktaDb]
    public async Task Admin_seed_bisa_login_dengan_password_demo()
    {
        await using var db = DataDb.Buka();
        var admin = await db.Pengguna.CariUsernameAsync("admin");

        Assert.NotNull(admin);
        Assert.Equal(Peran.Admin, admin.Peran);
        Assert.True(admin.Aktif);
        Assert.True(admin.VerifikasiPassword("SiagaPanas#2026"));
        Assert.False(admin.VerifikasiPassword("salah-total-1"));
        Assert.True(admin.BolehMengelolaPengguna());

        var petugas = await db.Pengguna.CariUsernameAsync("petugas");
        Assert.NotNull(petugas);
        Assert.Equal(Peran.Petugas, petugas.Peran);
        Assert.True(petugas.VerifikasiPassword("Petugas#2026"));
    }

    [FaktaDb]
    public async Task Username_tidak_dikenal_atau_beda_huruf_besar_mengembalikan_null()
    {
        await using var db = DataDb.Buka();
        Assert.Null(await db.Pengguna.CariUsernameAsync("tidak_ada_" + Guid.NewGuid().ToString("N")[..8]));
        Assert.Null(await db.Pengguna.CariUsernameAsync("ADMIN")); // pencocokan persis
    }

    [FaktaDb]
    public async Task LayananAkun_masuk_lewat_database_sungguhan()
    {
        await using var db = DataDb.Buka();
        var layanan = new LayananAkun(db.Pengguna);

        var ok = await layanan.MasukAsync("admin", "SiagaPanas#2026");
        var salah = await layanan.MasukAsync("admin", "SiagaPanas#2027");
        var asing = await layanan.MasukAsync("orang_asing", "SiagaPanas#2026");

        Assert.True(ok.Berhasil);
        Assert.Equal(AlasanGagalMasuk.PasswordSalah, salah.Alasan);
        Assert.Equal(AlasanGagalMasuk.TidakDitemukan, asing.Alasan);
    }

    [FaktaDb]
    public async Task Semua_dan_Ambil_memuat_hash_sehingga_password_bisa_diverifikasi()
    {
        await using var db = DataDb.Buka();
        var semua = await db.Pengguna.SemuaAsync();
        var admin = Assert.Single(semua, p => p.Username == "admin");
        Assert.True(admin.VerifikasiPassword("SiagaPanas#2026"));
        Assert.Contains(semua, p => p.Username == "petugas");

        var dariId = await db.Pengguna.AmbilAsync(admin.Id);
        Assert.NotNull(dariId);
        Assert.Equal("admin", dariId.Username);
        Assert.True(dariId.VerifikasiPassword("SiagaPanas#2026"));
        Assert.Null(await db.Pengguna.AmbilAsync(int.MaxValue));
    }

    [FaktaDb]
    public async Task Pengguna_Baru_disimpan_lalu_username_ganda_ditolak()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        string username = DataDb.Unik("uji_");

        var baru = Pengguna.Baru(username, "Petugas Uji", Peran.Petugas, "Rahasia123");
        int id = await db.Pengguna.SimpanAsync(baru);
        bersih.Tambah(() => db.Pengguna.HapusAsync(id));

        Assert.True(id > 0);
        Assert.Equal(id, baru.Id);
        var dimuat = await db.Pengguna.CariUsernameAsync(username);
        Assert.NotNull(dimuat);
        Assert.Equal(Peran.Petugas, dimuat.Peran);
        Assert.Equal("Petugas Uji", dimuat.Nama);
        Assert.True(dimuat.VerifikasiPassword("Rahasia123"));

        var ganda = Pengguna.Baru(username, "Ganda", Peran.Admin, "Rahasia123");
        var galat = await Assert.ThrowsAsync<GalatDataException>(() => db.Pengguna.SimpanAsync(ganda));
        Assert.Equal("Username sudah dipakai.", galat.Message);
    }

    [FaktaDb]
    public async Task Update_mengubah_data_tanpa_menyentuh_password_dan_SimpanDenganPassword_menggantinya()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        string username = DataDb.Unik("uji_");
        var p = Pengguna.Baru(username, "Nama Awal", Peran.Petugas, "Rahasia123");
        int id = await db.Pengguna.SimpanAsync(p);
        bersih.Tambah(() => db.Pengguna.HapusAsync(id));

        p.Nama = "Nama Baru";
        p.Aktif = false;
        Assert.Equal(id, await db.Pengguna.SimpanAsync(p));
        var setelahUbah = await db.Pengguna.AmbilAsync(id);
        Assert.NotNull(setelahUbah);
        Assert.Equal("Nama Baru", setelahUbah.Nama);
        Assert.False(setelahUbah.Aktif);
        Assert.True(setelahUbah.VerifikasiPassword("Rahasia123"));

        await db.Pengguna.SimpanDenganPasswordAsync(setelahUbah, "PasswordBaru456");
        var setelahPassword = await db.Pengguna.AmbilAsync(id);
        Assert.NotNull(setelahPassword);
        Assert.True(setelahPassword.VerifikasiPassword("PasswordBaru456"));
        Assert.False(setelahPassword.VerifikasiPassword("Rahasia123"));
    }

    [FaktaDb]
    public async Task SimpanDenganPassword_untuk_pengguna_baru_menyisipkan_dengan_hash_dari_password_itu()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        string username = DataDb.Unik("uji_");
        var p = Pengguna.Buat(0, username, "Lewat Layanan", Peran.Admin, "pbkdf2-sha256$1$AA==$AA==", true);

        int id = await db.Pengguna.SimpanDenganPasswordAsync(p, "Rahasia123");
        bersih.Tambah(() => db.Pengguna.HapusAsync(id));

        Assert.Equal(id, p.Id);
        Assert.True((await db.Pengguna.AmbilAsync(id))!.VerifikasiPassword("Rahasia123"));
        await Assert.ThrowsAsync<ArgumentException>(() => db.Pengguna.SimpanDenganPasswordAsync(p, "pendek"));
    }

    [FaktaDb]
    public async Task Update_dan_hapus_id_yang_tidak_ada_melempar_DataTidakDitemukan()
    {
        await using var db = DataDb.Buka();
        var hantu = Pengguna.Buat(int.MaxValue, DataDb.Unik("uji_"), "Hantu", Peran.Petugas, "pbkdf2-sha256$1$AA==$AA==", true);

        await Assert.ThrowsAsync<DataTidakDitemukanException>(() => db.Pengguna.SimpanAsync(hantu));
        await Assert.ThrowsAsync<DataTidakDitemukanException>(() => db.Pengguna.SimpanDenganPasswordAsync(hantu, "Rahasia123"));
        await Assert.ThrowsAsync<DataTidakDitemukanException>(() => db.Pengguna.HapusAsync(int.MaxValue));
    }

    [FaktaDb]
    public async Task Hapus_pengguna_menghilangkannya()
    {
        await using var db = DataDb.Buka();
        var p = Pengguna.Baru(DataDb.Unik("uji_"), "Sementara", Peran.Petugas, "Rahasia123");
        int id = await db.Pengguna.SimpanAsync(p);

        await db.Pengguna.HapusAsync(id);

        Assert.Null(await db.Pengguna.AmbilAsync(id));
    }
}
