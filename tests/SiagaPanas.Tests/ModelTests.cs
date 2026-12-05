using SiagaPanas.Core.Keamanan;
using SiagaPanas.Core.Model;
using static SiagaPanas.Tests.DataUji;

namespace SiagaPanas.Tests;

public class PenggunaTests
{
    private static readonly string Hash = PasswordHasher.Buat("Rahasia#2026");

    private static Pengguna Buat(Peran peran, string username = "budi.s", string nama = "Budi", bool aktif = true) =>
        Pengguna.Buat(1, username, nama, peran, Hash, aktif);

    [Fact]
    public void Buat_Admin_SubclassDanHak()
    {
        var p = Buat(Peran.Admin);
        Assert.IsType<Admin>(p);
        Assert.Equal(Peran.Admin, p.Peran);
        Assert.True(p.BolehMengelolaPengguna());
        Assert.True(p.BolehMengubahLokasi());
    }

    [Fact]
    public void Buat_Petugas_SubclassDanHak()
    {
        var p = Buat(Peran.Petugas);
        Assert.IsType<Petugas>(p);
        Assert.Equal(Peran.Petugas, p.Peran);
        Assert.False(p.BolehMengelolaPengguna());
        Assert.False(p.BolehMengubahLokasi());
    }

    [Fact]
    public void Menu_Admin_SemuaTujuhHalaman()
    {
        var menu = Buat(Peran.Admin).MenuTersedia();
        Assert.Equal(7, menu.Count);
        Assert.Equal(Enum.GetValues<HalamanId>().OrderBy(h => h), menu.OrderBy(h => h));
        Assert.Contains(HalamanId.Laporan, menu);
    }

    [Fact]
    public void Menu_Petugas_TanpaLaporan()
    {
        var menu = Buat(Peran.Petugas).MenuTersedia();
        Assert.Equal(6, menu.Count);
        Assert.DoesNotContain(HalamanId.Laporan, menu);
        Assert.Contains(HalamanId.Dashboard, menu);
        Assert.Contains(HalamanId.LokasiSaya, menu);
        Assert.Contains(HalamanId.JadwalKegiatan, menu);
        Assert.Contains(HalamanId.AksiInsiden, menu);
        Assert.Contains(HalamanId.JelajahKota, menu);
        Assert.Contains(HalamanId.Tentang, menu);
    }

    [Fact]
    public void VerifikasiPassword_MemakaiHashTersimpan()
    {
        var p = Buat(Peran.Admin);
        Assert.True(p.VerifikasiPassword("Rahasia#2026"));
        Assert.False(p.VerifikasiPassword("salah"));
    }

    [Fact]
    public void Properti_TersimpanDenganBenar()
    {
        var p = Pengguna.Buat(7, "ani_01", "  Ani Lestari  ", Peran.Petugas, Hash, false);
        Assert.Equal(7, p.Id);
        Assert.Equal("ani_01", p.Username);
        Assert.Equal("Ani Lestari", p.Nama);
        Assert.False(p.Aktif);
    }

    [Theory]
    [InlineData("ab")]                 // 2 karakter
    [InlineData("a234567890123456789012345678901")] // 31 karakter
    [InlineData("Budi")]               // huruf besar
    [InlineData("bu di")]              // spasi
    [InlineData("budi-s")]             // tanda hubung
    [InlineData("budi@x")]
    [InlineData("")]
    public void UsernameTidakValid_Ditolak(string username) =>
        Assert.Throws<ArgumentException>(() => Buat(Peran.Admin, username: username));

    [Theory]
    [InlineData("abc")]
    [InlineData("a2345678901234567890123456789a")] // 30 karakter
    [InlineData("a.b_c9")]
    public void UsernameValid_Diterima(string username) => Assert.Equal(username, Buat(Peran.Admin, username: username).Username);

    [Fact]
    public void NamaTidakValid_Ditolak()
    {
        Assert.Throws<ArgumentException>(() => Buat(Peran.Admin, nama: ""));
        Assert.Throws<ArgumentException>(() => Buat(Peran.Admin, nama: "   "));
        Assert.Throws<ArgumentException>(() => Buat(Peran.Admin, nama: new string('a', 81)));
        Assert.Equal(80, Buat(Peran.Admin, nama: new string('a', 80)).Nama.Length);
    }

    [Fact]
    public void HashKosong_Ditolak() =>
        Assert.Throws<ArgumentException>(() => Pengguna.Buat(1, "budi", "Budi", Peran.Admin, " ", true));

    [Fact]
    public void PeranTidakDikenal_Ditolak() =>
        Assert.Throws<ArgumentException>(() => Pengguna.Buat(1, "budi", "Budi", (Peran)99, Hash, true));

    [Fact]
    public void UbahUsernameLewatSetter_Divalidasi()
    {
        var p = Buat(Peran.Admin);
        Assert.Throws<ArgumentException>(() => p.Username = "X");
        p.Username = "baru.1";
        Assert.Equal("baru.1", p.Username);
    }
}

public class LokasiTests
{
    private static AksiRekomendasi Aksi(int id, JenisLokasi jenis, LevelRisiko level, int urutan, string teks) =>
        new(id, jenis, level, urutan, teks, null);

    [Theory]
    [InlineData(JenisLokasi.Sekolah, typeof(Sekolah))]
    [InlineData(JenisLokasi.Puskesmas, typeof(Puskesmas))]
    [InlineData(JenisLokasi.TempatKerja, typeof(TempatKerja))]
    [InlineData(JenisLokasi.Olahraga, typeof(LokasiOlahraga))]
    public void Buat_SubclassSesuaiJenis(JenisLokasi jenis, Type tipe)
    {
        var l = Lokasi.Buat(jenis, 3, "  SD Contoh  ", Yogyakarta, "Jl. Mawar");
        Assert.IsType(tipe, l);
        Assert.Equal(jenis, l.Jenis);
        Assert.Equal(3, l.Id);
        Assert.Equal("SD Contoh", l.Nama);
        Assert.Equal("Jl. Mawar", l.Alamat);
        Assert.Equal(Yogyakarta, l.Koordinat);
        Assert.Empty(l.KelompokRentan);
        Assert.False(l.PunyaKelompokRentan);
    }

    [Fact]
    public void Nama_Validasi()
    {
        Assert.Throws<ArgumentException>(() => Lokasi.Buat(JenisLokasi.Sekolah, 1, "  ", Yogyakarta, null));
        Assert.Throws<ArgumentException>(() => Lokasi.Buat(JenisLokasi.Sekolah, 1, new string('a', 81), Yogyakarta, null));
        Assert.Equal(80, Lokasi.Buat(JenisLokasi.Sekolah, 1, new string('a', 80), Yogyakarta, null).Nama.Length);
        var l = BuatLokasi();
        Assert.Throws<ArgumentException>(() => l.Nama = "");
    }

    [Fact]
    public void AturKelompokRentan_DuplikatKategori_Ditolak()
    {
        var l = BuatLokasi();
        Assert.Throws<ArgumentException>(() =>
            l.AturKelompokRentan([new(KategoriRentan.Anak, 3), new(KategoriRentan.Anak, 5)]));
        Assert.Empty(l.KelompokRentan); // tidak berubah jika gagal
    }

    [Fact]
    public void AturKelompokRentan_MenggantiSeluruhnya_DanPunyaKelompokRentan()
    {
        var l = BuatLokasi();
        l.AturKelompokRentan([new(KategoriRentan.Anak, 0), new(KategoriRentan.Lansia, 2)]);
        Assert.True(l.PunyaKelompokRentan);
        Assert.Equal(2, l.KelompokRentan.Count);
        l.AturKelompokRentan([new(KategoriRentan.Anak, 0)]);
        Assert.False(l.PunyaKelompokRentan);
        l.AturKelompokRentan([]);
        Assert.Empty(l.KelompokRentan);
    }

    [Fact]
    public void KelompokRentan_JumlahNegatif_Ditolak()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new KelompokRentan(KategoriRentan.Anak, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new KelompokRentan(KategoriRentan.Anak, 1) with { Jumlah = -1 });
        Assert.Equal(0, new KelompokRentan(KategoriRentan.Anak, 0).Jumlah);
        Assert.Equal(new KelompokRentan(KategoriRentan.Anak, 4), new KelompokRentan(KategoriRentan.Anak, 4));
    }

    [Theory]
    [InlineData(JenisLokasi.Sekolah)]
    [InlineData(JenisLokasi.Puskesmas)]
    [InlineData(JenisLokasi.TempatKerja)]
    [InlineData(JenisLokasi.Olahraga)]
    public void Bawaan_SatuSampaiTigaButirPerLevel(JenisLokasi jenis)
    {
        var l = BuatLokasi(jenis);
        foreach (var level in Enum.GetValues<LevelRisiko>())
        {
            var teks = l.RekomendasiUntuk(level, []);
            Assert.InRange(teks.Count, 1, 3);
            Assert.All(teks, t => Assert.False(string.IsNullOrWhiteSpace(t)));
        }
    }

    [Fact]
    public void RekomendasiUntuk_KatalogMenang_UrutBerdasarkanUrutan_FilterJenisDanLevel()
    {
        var l = BuatLokasi(JenisLokasi.Puskesmas);
        var katalog = new[]
        {
            Aksi(1, JenisLokasi.Puskesmas, LevelRisiko.Bahaya, 2, "kedua"),
            Aksi(2, JenisLokasi.Puskesmas, LevelRisiko.Bahaya, 1, "pertama"),
            Aksi(3, JenisLokasi.Sekolah, LevelRisiko.Bahaya, 1, "sekolah"),
            Aksi(4, JenisLokasi.Puskesmas, LevelRisiko.Waspada, 1, "waspada"),
        };
        Assert.Equal(["pertama", "kedua"], l.RekomendasiUntuk(LevelRisiko.Bahaya, katalog));
        Assert.Equal(["waspada"], l.RekomendasiUntuk(LevelRisiko.Waspada, katalog));
    }

    [Fact]
    public void RekomendasiUntuk_KatalogTanpaKecocokan_PakaiBawaan()
    {
        var l = BuatLokasi(JenisLokasi.Sekolah);
        var katalog = new[] { Aksi(1, JenisLokasi.Puskesmas, LevelRisiko.Bahaya, 1, "puskesmas") };
        Assert.Equal(l.RekomendasiUntuk(LevelRisiko.Bahaya, []), l.RekomendasiUntuk(LevelRisiko.Bahaya, katalog));
        Assert.DoesNotContain("puskesmas", l.RekomendasiUntuk(LevelRisiko.Bahaya, katalog));
    }

    [Fact]
    public void LokasiOlahraga_Bawaan_MenyebutCoolingBreakPosAirDanDurasi()
    {
        var gabung = string.Join(" | ",
            Enum.GetValues<LevelRisiko>().SelectMany(lv => BuatLokasi(JenisLokasi.Olahraga).RekomendasiUntuk(lv, []))).ToLowerInvariant();
        Assert.Contains("cooling break", gabung);
        Assert.Contains("pos air minum", gabung);
        Assert.Contains("persingkat durasi", gabung);
    }

    [Fact]
    public void Polimorfisme_JenisBerbedaRekomendasiBerbeda()
    {
        var teks = Enum.GetValues<JenisLokasi>()
            .Select(j => string.Join("|", BuatLokasi(j).RekomendasiUntuk(LevelRisiko.Bahaya, [])))
            .ToList();
        Assert.Equal(4, teks.Distinct().Count());
    }
}

public class KegiatanTests
{
    [Fact]
    public void Valid_PropertiTersimpan()
    {
        var k = new Kegiatan(5, 2, "  Upacara  ", Jam(7), Jam(8).AddMinutes(30), Intensitas.Ringan, true,
            JenisOlahraga.Lari, ProfilPeserta.Terlatih, 40);
        Assert.Equal("Upacara", k.Nama);
        Assert.Equal(40, k.JumlahPeserta);
        Assert.Equal(StatusKegiatan.Terjadwal, k.Status);
        Assert.True(k.AdalahOlahraga);
        Assert.Equal(2, k.DurasiJam);
    }

    [Fact]
    public void AdalahOlahraga_TergantungJenisOlahraga() =>
        Assert.False(BuatKegiatan(Jam(7), Jam(8)).AdalahOlahraga);

    [Theory]
    [InlineData(60, 1)]
    [InlineData(61, 2)]
    [InlineData(120, 2)]
    [InlineData(1, 1)]
    [InlineData(720, 12)]
    public void DurasiJam_DibulatkanKeAtas(int menit, int jam) =>
        Assert.Equal(jam, BuatKegiatan(Jam(6), Jam(6).AddMinutes(menit)).DurasiJam);

    [Fact]
    public void SelesaiTidakSetelahMulai_Ditolak()
    {
        Assert.Throws<ArgumentException>(() => BuatKegiatan(Jam(8), Jam(8)));
        Assert.Throws<ArgumentException>(() => BuatKegiatan(Jam(9), Jam(8)));
    }

    [Fact]
    public void DurasiLebihDari12Jam_Ditolak()
    {
        Assert.Throws<ArgumentException>(() => BuatKegiatan(Jam(6), Jam(18).AddMinutes(1)));
        Assert.Equal(12, BuatKegiatan(Jam(6), Jam(18)).DurasiJam);
    }

    [Fact]
    public void AturWaktu_GagalTidakMengubahNilaiLama()
    {
        var k = BuatKegiatan(Jam(8), Jam(9));
        Assert.Throws<ArgumentException>(() => k.AturWaktu(Jam(10), Jam(9)));
        Assert.Equal(Jam(8), k.Mulai);
        Assert.Equal(Jam(9), k.Selesai);
        k.AturWaktu(Jam(10), Jam(12));
        Assert.Equal(2, k.DurasiJam);
    }

    [Fact]
    public void Nama_Validasi()
    {
        Assert.Throws<ArgumentException>(() => new Kegiatan(0, 1, " ", Jam(8), Jam(9), Intensitas.Ringan, true));
        Assert.Throws<ArgumentException>(() => new Kegiatan(0, 1, new string('x', 101), Jam(8), Jam(9), Intensitas.Ringan, true));
        Assert.Equal(100, new Kegiatan(0, 1, new string('x', 100), Jam(8), Jam(9), Intensitas.Ringan, true).Nama.Length);
    }

    [Fact]
    public void JumlahPeserta_Validasi()
    {
        var k = BuatKegiatan(Jam(8), Jam(9));
        Assert.Throws<ArgumentOutOfRangeException>(() => k.JumlahPeserta = 0);
        k.JumlahPeserta = 1;
        k.JumlahPeserta = null;
        Assert.Null(k.JumlahPeserta);
    }
}

public class InsidenTests
{
    private static Insiden Buat(int jumlah = 1, string tindakan = "Diberi minum") =>
        new(0, 1, Jam(10), KategoriInsiden.Pingsan, jumlah, tindakan, 2);

    [Fact]
    public void Valid_PropertiTersimpan()
    {
        var i = Buat(3);
        Assert.Equal(3, i.JumlahOrang);
        Assert.Equal(KategoriInsiden.Pingsan, i.Kategori);
        Assert.Equal(2, i.DicatatOleh);
        Assert.Equal(Jam(10), i.Waktu);
    }

    [Fact]
    public void JumlahOrang_MinimalSatu()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Buat(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Buat(-2));
        var i = Buat();
        Assert.Throws<ArgumentOutOfRangeException>(() => i.JumlahOrang = 0);
    }

    [Fact]
    public void Tindakan_Maksimal500()
    {
        Assert.Equal(500, Buat(tindakan: new string('a', 500)).Tindakan.Length);
        Assert.Throws<ArgumentException>(() => Buat(tindakan: new string('a', 501)));
    }

    [Fact]
    public void Tindakan_KosongDiperbolehkan() => Assert.Equal("", Buat(tindakan: "").Tindakan);
}
