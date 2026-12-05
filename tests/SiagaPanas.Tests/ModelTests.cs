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

    [Fact]
    public void Baru_IdNol_Aktif_HashTerbentukDariPassword()
    {
        var p = Pengguna.Baru("ani_01", "  Ani  ", Peran.Petugas, "Rahasia123");
        Assert.Equal(0, p.Id);
        Assert.True(p.Aktif);
        Assert.IsType<Petugas>(p);
        Assert.Equal("Ani", p.Nama);
        Assert.True(p.VerifikasiPassword("Rahasia123"));
        Assert.False(p.VerifikasiPassword("Rahasia124"));
        string hash = p.AmbilHashUntukPenyimpanan();
        Assert.StartsWith("pbkdf2-sha256$100000$", hash);
        Assert.NotEqual(hash, Pengguna.Baru("ani_01", "Ani", Peran.Petugas, "Rahasia123").AmbilHashUntukPenyimpanan()); // salt acak
        Assert.True(PasswordHasher.Verifikasi("Rahasia123", hash));
    }

    [Theory]
    [InlineData("pendek1", "Password minimal 8 karakter.")]
    [InlineData("TanpaAngka", "Password harus memuat angka.")]
    [InlineData("12345678", "Password harus memuat huruf.")]
    public void Baru_PasswordLemah_ArgumentExceptionDenganPesanAturan(string password, string pesan)
    {
        var ex = Assert.Throws<ArgumentException>(() => Pengguna.Baru("ani_01", "Ani", Peran.Admin, password));
        Assert.StartsWith(pesan, ex.Message);
    }

    [Fact]
    public void Baru_UsernameAtauPeranTidakValid_Ditolak()
    {
        Assert.Throws<ArgumentException>(() => Pengguna.Baru("Ani", "Ani", Peran.Admin, "Rahasia123"));
        Assert.Throws<ArgumentException>(() => Pengguna.Baru("ani_01", "Ani", (Peran)9, "Rahasia123"));
        Assert.Throws<ArgumentException>(() => Pengguna.Baru("ani_01", "Ani", Peran.Admin, null!));
    }

    [Fact]
    public void AmbilHashUntukPenyimpanan_SamaDenganHashPembuatan() =>
        Assert.Equal(Hash, Buat(Peran.Admin).AmbilHashUntukPenyimpanan());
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
    public void Koordinat_SetterMenolakNull()
    {
        var l = BuatLokasi();
        Assert.Throws<ArgumentNullException>(() => l.Koordinat = null!);
        Assert.Equal(Yogyakarta, l.Koordinat);
        l.Koordinat = new Koordinat(1, 2);
        Assert.Equal(new Koordinat(1, 2), l.Koordinat);
        Assert.Throws<ArgumentNullException>(() => Lokasi.Buat(JenisLokasi.Sekolah, 1, "A", null!, null));
    }

    [Fact]
    public void KelompokRentan_HanyaBaca_TidakBisaDiubahDariLuar()
    {
        var l = BuatLokasi();
        l.AturKelompokRentan([new(KategoriRentan.Anak, 3)]);
        var daftar = l.KelompokRentan;
        Assert.False(daftar is List<KelompokRentan>);
        var ilist = Assert.IsAssignableFrom<IList<KelompokRentan>>(daftar);
        Assert.True(ilist.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => ilist.Add(new KelompokRentan(KategoriRentan.Lansia, 1)));
        Assert.Single(l.KelompokRentan);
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
    public void JenisOlahragaTerisi_ProfilKosong_JadiBelumTerlatih()
    {
        var k = BuatKegiatan(Jam(8), Jam(9), olahraga: JenisOlahraga.Lari, profil: null);
        Assert.Equal(ProfilPeserta.BelumTerlatih, k.ProfilPeserta);
        Assert.True(k.AdalahOlahraga);
        var t = BuatKegiatan(Jam(8), Jam(9), olahraga: JenisOlahraga.Lari, profil: ProfilPeserta.Terlatih);
        Assert.Equal(ProfilPeserta.Terlatih, t.ProfilPeserta);
    }

    [Fact]
    public void JenisOlahragaKosong_ProfilDipaksaNull()
    {
        var k = BuatKegiatan(Jam(8), Jam(9), olahraga: null, profil: ProfilPeserta.Terlatih);
        Assert.Null(k.JenisOlahraga);
        Assert.Null(k.ProfilPeserta);
        k.ProfilPeserta = ProfilPeserta.Terlatih; // tetap null selama bukan olahraga
        Assert.Null(k.ProfilPeserta);
    }

    [Fact]
    public void PasanganOlahragaProfil_TetapKonsistenSaatDiubah()
    {
        var k = BuatKegiatan(Jam(8), Jam(9), olahraga: JenisOlahraga.Lari, profil: ProfilPeserta.Terlatih);
        k.JenisOlahraga = JenisOlahraga.Hiking;              // ganti jenis: profil dipertahankan
        Assert.Equal(ProfilPeserta.Terlatih, k.ProfilPeserta);
        k.ProfilPeserta = null;                              // olahraga tidak boleh tanpa profil
        Assert.Equal(ProfilPeserta.BelumTerlatih, k.ProfilPeserta);
        k.JenisOlahraga = null;                              // bukan olahraga: profil ikut kosong
        Assert.Null(k.ProfilPeserta);
        k.JenisOlahraga = JenisOlahraga.SepakBola;           // jadi olahraga lagi: bawaan konservatif
        Assert.Equal(ProfilPeserta.BelumTerlatih, k.ProfilPeserta);
        // invarian DB: keduanya null atau keduanya terisi
        Assert.Equal(k.JenisOlahraga is null, k.ProfilPeserta is null);
    }

    [Fact]
    public void WaktuUtc_Ditolak_DenganPesanIndonesia()
    {
        var utc = DateTime.SpecifyKind(Jam(8), DateTimeKind.Utc);
        var ex = Assert.Throws<ArgumentException>(() => BuatKegiatan(utc, Jam(9)));
        Assert.Contains("WIB lokal", ex.Message);
        Assert.Throws<ArgumentException>(() => BuatKegiatan(Jam(8), DateTime.SpecifyKind(Jam(9), DateTimeKind.Utc)));
        var k = BuatKegiatan(Jam(8), Jam(9));
        Assert.Throws<ArgumentException>(() => k.AturWaktu(utc, utc.AddHours(1)));
        Assert.Equal(Jam(8), k.Mulai); // tidak berubah
        k.AturWaktu(DateTime.SpecifyKind(Jam(10), DateTimeKind.Local), DateTime.SpecifyKind(Jam(11), DateTimeKind.Unspecified)); // Local/Unspecified diterima
        Assert.Equal(1, k.DurasiJam);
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

public class PembacaanCuacaTests
{
    [Fact]
    public void Valid_BatasDiterima()
    {
        _ = new PembacaanCuaca(Jam(8), -50, 0);
        _ = new PembacaanCuaca(Jam(8), 70, 100, 80, 15);
        var p = new PembacaanCuaca(Jam(8), 30, 70, 35.5, 7);
        Assert.Equal((30.0, 70.0, 35.5, 7.0), (p.SuhuC, p.Kelembapan, p.SuhuSemuC, p.IndeksUv));
    }

    [Theory]
    [InlineData(double.NaN, 50)]
    [InlineData(double.PositiveInfinity, 50)]
    [InlineData(double.NegativeInfinity, 50)]
    [InlineData(-50.1, 50)]
    [InlineData(70.1, 50)]
    [InlineData(30, double.NaN)]
    [InlineData(30, double.PositiveInfinity)]
    [InlineData(30, -0.1)]
    [InlineData(30, 100.1)]
    public void SuhuAtauKelembapanTidakValid_Ditolak(double suhu, double rh) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new PembacaanCuaca(Jam(8), suhu, rh));

    [Fact]
    public void NilaiOpsionalTakHingga_Ditolak()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PembacaanCuaca(Jam(8), 30, 70, double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PembacaanCuaca(Jam(8), 30, 70, null, double.PositiveInfinity));
        _ = new PembacaanCuaca(Jam(8), 30, 70, null, null); // null boleh
    }

    [Fact]
    public void WithExpression_JugaDivalidasi()
    {
        var p = new PembacaanCuaca(Jam(8), 30, 70);
        Assert.Throws<ArgumentOutOfRangeException>(() => p with { SuhuC = double.NaN });
        Assert.Throws<ArgumentOutOfRangeException>(() => p with { Kelembapan = 101 });
        Assert.Throws<ArgumentException>(() => p with { Waktu = DateTime.SpecifyKind(Jam(9), DateTimeKind.Utc) });
        Assert.Equal(31, (p with { SuhuC = 31 }).SuhuC);
    }

    [Fact]
    public void WaktuUtc_Ditolak() =>
        Assert.Contains("WIB lokal", Assert.Throws<ArgumentException>(() =>
            new PembacaanCuaca(DateTime.SpecifyKind(Jam(8), DateTimeKind.Utc), 30, 70)).Message);

    [Fact]
    public void Record_SamaNilai_Sama() =>
        Assert.Equal(new PembacaanCuaca(Jam(8), 30, 70, 33, 2), new PembacaanCuaca(Jam(8), 30, 70, 33, 2));

    [Fact]
    public void SuhuDanKelembapanValid_Pemeriksa()
    {
        Assert.True(PembacaanCuaca.SuhuDanKelembapanValid(30, 70));
        Assert.False(PembacaanCuaca.SuhuDanKelembapanValid(99, 70));
        Assert.False(PembacaanCuaca.SuhuDanKelembapanValid(30, 120));
        Assert.False(PembacaanCuaca.SuhuDanKelembapanValid(double.NaN, 70));
    }
}
