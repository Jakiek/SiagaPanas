using SiagaPanas.Data;
using SiagaPanas.Data.Postgres;

namespace SiagaPanas.Tests;

public class DataKoneksiTests
{
    // ---- tidak butuh database ----
    [Fact]
    public async Task Server_tidak_terjangkau_dilaporkan_tanpa_melempar()
    {
        await using var db = new BasisData("Host=127.0.0.1;Port=1;Database=x;Username=u;Password=p;Timeout=3");

        var hasil = await db.UjiKoneksiAsync();

        Assert.False(hasil.Berhasil);
        Assert.Contains("menjangkau", hasil.Pesan);
        Assert.DoesNotContain("Password=", hasil.Pesan);
    }

    [Fact]
    public async Task Connection_string_rusak_dilaporkan_tanpa_melempar_dan_repositori_melempar_GalatData()
    {
        await using var db = new BasisData("ini bukan connection string");

        var hasil = await db.UjiKoneksiAsync();
        Assert.False(hasil.Berhasil);
        Assert.Contains("tidak valid", hasil.Pesan);

        var galat = await Assert.ThrowsAsync<GalatDataException>(() => db.Pengguna.SemuaAsync());
        Assert.Contains("tidak valid", galat.Message);
    }

    [Fact]
    public async Task Server_mati_membuat_repositori_melempar_GalatData_berpesan_Indonesia()
    {
        await using var db = new BasisData("Host=127.0.0.1;Port=1;Database=x;Username=u;Password=p;Timeout=3");

        var galat = await Assert.ThrowsAsync<GalatDataException>(() => db.Lokasi.SemuaAsync());

        Assert.StartsWith("Tidak dapat terhubung ke database", galat.Message);
    }

    [Fact]
    public void Connection_string_kosong_ditolak()
    {
        Assert.Throws<ArgumentException>(() => new BasisData("  "));
    }

    // ---- butuh database ----
    [FaktaDb]
    public async Task Uji_koneksi_berhasil_menyebut_versi_server_dan_skema()
    {
        await using var db = DataDb.Buka();

        var hasil = await db.UjiKoneksiAsync();

        Assert.True(hasil.Berhasil, hasil.Pesan);
        Assert.Contains("PostgreSQL", hasil.Pesan);
        Assert.Matches(@"PostgreSQL \d+\.\d+", hasil.Pesan);
        Assert.Contains("Skema SiagaPanas ditemukan", hasil.Pesan);
    }

    [FaktaDb]
    public async Task Uji_koneksi_password_salah_memberi_pesan_password_tanpa_membocorkannya()
    {
        string cs = DataDb.Ubah(b => b.Password = "password_yang_salah_123");
        await using var db = new BasisData(cs);

        var hasil = await db.UjiKoneksiAsync();

        Assert.False(hasil.Berhasil);
        Assert.Contains("password", hasil.Pesan);
        Assert.DoesNotContain("password_yang_salah_123", hasil.Pesan);

        var galat = await Assert.ThrowsAsync<GalatDataException>(() => db.Pengguna.SemuaAsync());
        Assert.Contains("password", galat.Message);
    }

    [FaktaDb]
    public async Task Uji_koneksi_database_tidak_ada_memberi_pesan_database_belum_ada()
    {
        string cs = DataDb.Ubah(b => b.Database = "db_yang_tidak_ada_xyz");
        await using var db = new BasisData(cs);

        var hasil = await db.UjiKoneksiAsync();

        Assert.False(hasil.Berhasil);
        Assert.Contains("belum ada", hasil.Pesan);
        Assert.Contains("db_yang_tidak_ada_xyz", hasil.Pesan);
    }

    [FaktaDb]
    public async Task Uji_koneksi_database_tanpa_skema_menyuruh_menjalankan_Siapkan_Database()
    {
        string cs = DataDb.Ubah(b => b.Database = "postgres"); // ada, tetapi bukan database SiagaPanas
        await using var db = new BasisData(cs);

        var hasil = await db.UjiKoneksiAsync();

        Assert.False(hasil.Berhasil);
        Assert.Contains("Siapkan-Database", hasil.Pesan);
    }

    [FaktaDb]
    public async Task Nama_fungsi_dan_parameter_di_luar_daftar_putih_ditolak_sebelum_dieksekusi()
    {
        await using var db = DataDb.Buka();
        var pemanggil = new PemanggilFungsi(new Lazy<Npgsql.NpgsqlDataSource>(() => Npgsql.NpgsqlDataSource.Create(DataDb.ConnectionString!)));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            pemanggil.JalankanFungsiAsync("st_select_lokasi; DROP TABLE lokasi", _ => { }, r => 0));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            pemanggil.SkalarAsync<int>("st_delete_lokasi", p => p.Int("p_id; DROP TABLE lokasi", 1)));
        Assert.True((await db.Lokasi.SemuaAsync()).Count >= 3);
    }
}
