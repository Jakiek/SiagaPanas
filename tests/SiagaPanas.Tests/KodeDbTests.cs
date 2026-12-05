using SiagaPanas.Core.Model;

namespace SiagaPanas.Tests;

public class KodeDbTests
{
    // Nilai persis dari docs/kontrak-domain.md.
    [Theory]
    [InlineData(Peran.Admin, "admin")]
    [InlineData(Peran.Petugas, "petugas")]
    public void Peran_Petakan(Peran e, string teks) => Periksa(e, teks);

    [Theory]
    [InlineData(JenisLokasi.Sekolah, "sekolah")]
    [InlineData(JenisLokasi.Puskesmas, "puskesmas")]
    [InlineData(JenisLokasi.TempatKerja, "tempat_kerja")]
    [InlineData(JenisLokasi.Olahraga, "olahraga")]
    public void JenisLokasi_Petakan(JenisLokasi e, string teks) => Periksa(e, teks);

    [Theory]
    [InlineData(KategoriRentan.Anak, "anak")]
    [InlineData(KategoriRentan.Lansia, "lansia")]
    [InlineData(KategoriRentan.IbuHamil, "ibu_hamil")]
    [InlineData(KategoriRentan.PenyakitKronis, "penyakit_kronis")]
    [InlineData(KategoriRentan.PekerjaLapangan, "pekerja_lapangan")]
    public void KategoriRentan_Petakan(KategoriRentan e, string teks) => Periksa(e, teks);

    [Theory]
    [InlineData(Intensitas.Ringan, "ringan")]
    [InlineData(Intensitas.Sedang, "sedang")]
    [InlineData(Intensitas.Berat, "berat")]
    public void Intensitas_Petakan(Intensitas e, string teks) => Periksa(e, teks);

    [Theory]
    [InlineData(JenisOlahraga.Lari, "lari")]
    [InlineData(JenisOlahraga.SepakBola, "sepak_bola")]
    [InlineData(JenisOlahraga.Bersepeda, "bersepeda")]
    [InlineData(JenisOlahraga.Hiking, "hiking")]
    [InlineData(JenisOlahraga.Lainnya, "lainnya")]
    public void JenisOlahraga_Petakan(JenisOlahraga e, string teks) => Periksa(e, teks);

    [Theory]
    [InlineData(ProfilPeserta.Terlatih, "terlatih")]
    [InlineData(ProfilPeserta.BelumTerlatih, "belum_terlatih")]
    public void ProfilPeserta_Petakan(ProfilPeserta e, string teks) => Periksa(e, teks);

    [Theory]
    [InlineData(StatusKegiatan.Terjadwal, "terjadwal")]
    [InlineData(StatusKegiatan.Dipindah, "dipindah")]
    [InlineData(StatusKegiatan.Dibatalkan, "dibatalkan")]
    [InlineData(StatusKegiatan.Selesai, "selesai")]
    public void StatusKegiatan_Petakan(StatusKegiatan e, string teks) => Periksa(e, teks);

    [Theory]
    [InlineData(KategoriInsiden.Pingsan, "pingsan")]
    [InlineData(KategoriInsiden.Dehidrasi, "dehidrasi")]
    [InlineData(KategoriInsiden.KramPanas, "kram_panas")]
    [InlineData(KategoriInsiden.KelelahanPanas, "kelelahan_panas")]
    [InlineData(KategoriInsiden.HeatStroke, "heat_stroke")]
    [InlineData(KategoriInsiden.Lainnya, "lainnya")]
    public void KategoriInsiden_Petakan(KategoriInsiden e, string teks) => Periksa(e, teks);

    [Theory]
    [InlineData(JenisMetode.HeatIndex, "heat_index")]
    [InlineData(JenisMetode.Wbgt, "wbgt")]
    public void JenisMetode_Petakan(JenisMetode e, string teks) => Periksa(e, teks);

    private static void Periksa<TEnum>(TEnum e, string teks) where TEnum : struct, Enum
    {
        Assert.Equal(teks, KodeDb.KeDb(e));
        Assert.Equal(e, KodeDb.DariDb<TEnum>(teks));
    }

    // Setiap nilai enum yang disimpan di DB harus bisa bolak-balik (menangkap nilai enum baru yang lupa dipetakan).
    [Fact] public void RoundTrip_SemuaNilai_Peran() => RoundTrip<Peran>();
    [Fact] public void RoundTrip_SemuaNilai_JenisLokasi() => RoundTrip<JenisLokasi>();
    [Fact] public void RoundTrip_SemuaNilai_KategoriRentan() => RoundTrip<KategoriRentan>();
    [Fact] public void RoundTrip_SemuaNilai_Intensitas() => RoundTrip<Intensitas>();
    [Fact] public void RoundTrip_SemuaNilai_JenisOlahraga() => RoundTrip<JenisOlahraga>();
    [Fact] public void RoundTrip_SemuaNilai_ProfilPeserta() => RoundTrip<ProfilPeserta>();
    [Fact] public void RoundTrip_SemuaNilai_StatusKegiatan() => RoundTrip<StatusKegiatan>();
    [Fact] public void RoundTrip_SemuaNilai_KategoriInsiden() => RoundTrip<KategoriInsiden>();
    [Fact] public void RoundTrip_SemuaNilai_JenisMetode() => RoundTrip<JenisMetode>();

    private static void RoundTrip<TEnum>() where TEnum : struct, Enum
    {
        var teksTerpakai = new HashSet<string>();
        foreach (var nilai in Enum.GetValues<TEnum>())
        {
            string teks = KodeDb.KeDb(nilai);
            Assert.True(teksTerpakai.Add(teks), $"Teks ganda: {teks}");
            Assert.Equal(nilai, KodeDb.DariDb<TEnum>(teks));
        }
    }

    [Fact]
    public void DariDb_TeksTidakDikenal_Melempar()
    {
        Assert.Throws<ArgumentException>(() => KodeDb.DariDb<JenisLokasi>("gedung"));
        Assert.Throws<ArgumentException>(() => KodeDb.DariDb<JenisLokasi>(""));
        Assert.Throws<ArgumentException>(() => KodeDb.DariDb<JenisLokasi>(null!));
        Assert.Throws<ArgumentException>(() => KodeDb.DariDb<JenisLokasi>("Sekolah")); // sensitif huruf besar
        Assert.Throws<ArgumentException>(() => KodeDb.DariDb<JenisLokasi>("TempatKerja")); // nama C#, bukan nama DB
    }

    [Fact]
    public void KeDb_NilaiEnumDiLuarDaftar_Melempar() =>
        Assert.Throws<ArgumentException>(() => KodeDb.KeDb((JenisLokasi)99));

    [Fact]
    public void LevelRisiko_TidakDipetakanKeTeks_PakaiAngkaSmallint()
    {
        Assert.Throws<ArgumentException>(() => KodeDb.KeDb(LevelRisiko.Bahaya));
        Assert.Throws<ArgumentException>(() => KodeDb.DariDb<LevelRisiko>("3"));
    }

    [Fact]
    public void KeDb_EnumYangTidakDisimpan_Melempar() =>
        Assert.Throws<ArgumentException>(() => KodeDb.KeDb(HalamanId.Dashboard));

    [Fact]
    public void LevelRisiko_AngkaSmallint()
    {
        foreach (var level in Enum.GetValues<LevelRisiko>())
        {
            Assert.Equal((short)(int)level, KodeDb.KeAngka(level));
            Assert.Equal(level, KodeDb.LevelDariAngka((int)level));
        }
        Assert.Throws<ArgumentException>(() => KodeDb.LevelDariAngka(5));
        Assert.Throws<ArgumentException>(() => KodeDb.LevelDariAngka(-1));
    }

    [Fact]
    public void LevelRisiko_NilaiAngkaSesuaiKontrak()
    {
        Assert.Equal(0, (int)LevelRisiko.Aman);
        Assert.Equal(1, (int)LevelRisiko.Waspada);
        Assert.Equal(2, (int)LevelRisiko.SangatWaspada);
        Assert.Equal(3, (int)LevelRisiko.Bahaya);
        Assert.Equal(4, (int)LevelRisiko.BahayaEkstrem);
    }
}
