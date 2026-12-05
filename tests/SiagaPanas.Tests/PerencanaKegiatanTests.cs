using SiagaPanas.Core.Model;
using SiagaPanas.Core.Penilaian;
using static SiagaPanas.Tests.DataUji;

namespace SiagaPanas.Tests;

public class CekBentrokTests
{
    private static PerencanaKegiatan Perencana(Func<DateTime, LevelRisiko> level) => new(PenilaiPalsu(level));

    private static Func<DateTime, LevelRisiko> LevelPadaJam(LevelRisiko level, params int[] jamBermasalah) =>
        w => jamBermasalah.Contains(w.Hour) ? level : LevelRisiko.Aman;

    [Fact]
    public void DalamRuang_TidakPernahBentrok()
    {
        var k = BuatKegiatan(Jam(9), Jam(12), luarRuang: false);
        var hasil = Perencana(_ => LevelRisiko.BahayaEkstrem).CekBentrok(k, BuatLokasi(), Rentang(6, 18));
        Assert.False(hasil.Bentrok);
        Assert.Empty(hasil.JamBermasalah);
        Assert.Empty(hasil.SemuaJam);
        Assert.Equal(LevelRisiko.Aman, hasil.LevelTertinggi);
    }

    [Fact]
    public void LuarRuang_SangatWaspada_Bentrok()
    {
        var k = BuatKegiatan(Jam(9), Jam(12));
        var hasil = Perencana(LevelPadaJam(LevelRisiko.SangatWaspada, 10)).CekBentrok(k, BuatLokasi(), Rentang(6, 18));
        Assert.True(hasil.Bentrok);
        Assert.Equal(LevelRisiko.SangatWaspada, hasil.LevelTertinggi);
        Assert.Equal([Jam(10)], hasil.JamBermasalah.Select(j => j.Waktu));
        Assert.Equal([Jam(9), Jam(10), Jam(11)], hasil.SemuaJam.Select(j => j.Waktu));
        Assert.Equal(JenisMetode.HeatIndex, hasil.Metode);
    }

    [Fact]
    public void LuarRuang_HanyaWaspada_TidakBentrok()
    {
        var k = BuatKegiatan(Jam(9), Jam(12));
        var hasil = Perencana(_ => LevelRisiko.Waspada).CekBentrok(k, BuatLokasi(), Rentang(6, 18));
        Assert.False(hasil.Bentrok);
        Assert.Equal(LevelRisiko.Waspada, hasil.LevelTertinggi);
        Assert.Empty(hasil.JamBermasalah);
        Assert.Equal(3, hasil.SemuaJam.Count);
    }

    [Fact]
    public void JamSelesai_Dikecualikan()
    {
        // Kegiatan 09.00–11.00 → jam 11.00 di luar [Mulai, Selesai).
        var k = BuatKegiatan(Jam(9), Jam(11));
        var hasil = Perencana(LevelPadaJam(LevelRisiko.Bahaya, 11)).CekBentrok(k, BuatLokasi(), Rentang(6, 18));
        Assert.False(hasil.Bentrok);
        Assert.Equal(2, hasil.SemuaJam.Count);
    }

    [Fact]
    public void JamMulai_Disertakan()
    {
        var k = BuatKegiatan(Jam(9), Jam(11));
        var hasil = Perencana(LevelPadaJam(LevelRisiko.Bahaya, 9)).CekBentrok(k, BuatLokasi(), Rentang(6, 18));
        Assert.True(hasil.Bentrok);
        Assert.Equal(Jam(9), hasil.JamBermasalah.Single().Waktu);
    }

    [Fact]
    public void JamSebelumMulai_TidakDihitung()
    {
        var k = BuatKegiatan(Jam(9), Jam(11));
        var hasil = Perencana(LevelPadaJam(LevelRisiko.Bahaya, 8)).CekBentrok(k, BuatLokasi(), Rentang(6, 18));
        Assert.False(hasil.Bentrok);
    }

    [Fact]
    public void MulaiSetengahJam_JamPenuhYangBeririsanDihitung()
    {
        // 09.30–11.00: jam 09.00 (09.00–10.00) beririsan; jam 11.00 tidak.
        var k = BuatKegiatan(Jam(9).AddMinutes(30), Jam(11));
        var hasil = Perencana(LevelPadaJam(LevelRisiko.Bahaya, 9)).CekBentrok(k, BuatLokasi(), Rentang(6, 18));
        Assert.True(hasil.Bentrok);
        Assert.Equal([Jam(9), Jam(10)], hasil.SemuaJam.Select(j => j.Waktu));
    }

    [Fact]
    public void SelesaiSetengahJam_JamTerakhirBeririsanDihitung()
    {
        // 09.00–10.30: jam 10.00 beririsan.
        var k = BuatKegiatan(Jam(9), Jam(10).AddMinutes(30));
        var hasil = Perencana(LevelPadaJam(LevelRisiko.Bahaya, 10)).CekBentrok(k, BuatLokasi(), Rentang(6, 18));
        Assert.True(hasil.Bentrok);
    }

    [Fact]
    public void LevelEfektif_MemakaiPenyesuaianLokasi()
    {
        // Dasar Waspada + sekolah dengan anak → efektif Sangat Waspada → bentrok.
        var k = BuatKegiatan(Jam(9), Jam(11));
        var hasil = Perencana(_ => LevelRisiko.Waspada).CekBentrok(k, BuatLokasi(JenisLokasi.Sekolah, 10), Rentang(6, 18));
        Assert.True(hasil.Bentrok);
    }

    [Fact]
    public void KegiatanOlahraga_MemakaiMetodeWbgt()
    {
        var k = BuatKegiatan(Jam(9), Jam(11), olahraga: JenisOlahraga.Lari);
        var hasil = Perencana(_ => LevelRisiko.Aman).CekBentrok(k, BuatLokasi(JenisLokasi.Olahraga), Rentang(6, 18));
        Assert.Equal(JenisMetode.Wbgt, hasil.Metode);
        Assert.All(hasil.SemuaJam, j => Assert.Equal(JenisMetode.Wbgt, j.Metode));
    }

    [Fact]
    public void TanpaDataCuaca_TidakTerbuktiBentrok_TapiDataTidakLengkap()
    {
        // Tanpa data bukan "Aman": Bentrok false hanya berarti tidak terbukti; DataLengkap false dan jam tanpa data dihitung.
        var hasil = Perencana(_ => LevelRisiko.Bahaya).CekBentrok(BuatKegiatan(Jam(9), Jam(11)), BuatLokasi(), []);
        Assert.False(hasil.Bentrok);
        Assert.Equal(LevelRisiko.Aman, hasil.LevelTertinggi);
        Assert.False(hasil.DataLengkap);
        Assert.Equal(2, hasil.JamTanpaData);
        Assert.Empty(hasil.SemuaJam);
    }

    [Fact]
    public void DataLengkap_SemuaJamKegiatanAda()
    {
        var hasil = Perencana(_ => LevelRisiko.Aman).CekBentrok(BuatKegiatan(Jam(9), Jam(12)), BuatLokasi(), Rentang(6, 18));
        Assert.True(hasil.DataLengkap);
        Assert.Equal(0, hasil.JamTanpaData);
    }

    [Fact]
    public void DataTidakLengkap_JamHilangDiTengah()
    {
        var data = Rentang(6, 18).Where(c => c.Waktu.Hour != 10).ToList();
        var hasil = Perencana(_ => LevelRisiko.Aman).CekBentrok(BuatKegiatan(Jam(9), Jam(12)), BuatLokasi(), data);
        Assert.False(hasil.DataLengkap);
        Assert.Equal(1, hasil.JamTanpaData);
        Assert.Equal(2, hasil.SemuaJam.Count);
    }

    [Fact]
    public void DataTidakLengkap_HanyaJamDiLuarKegiatanTersedia()
    {
        var hasil = Perencana(_ => LevelRisiko.Bahaya).CekBentrok(BuatKegiatan(Jam(9), Jam(12)), BuatLokasi(), Rentang(13, 18));
        Assert.False(hasil.DataLengkap);
        Assert.Equal(3, hasil.JamTanpaData);
    }

    [Fact]
    public void JamSetengah_JamPenuhYangBeririsanDiharapkan()
    {
        // 09.30–11.00 butuh jam 09 dan 10; hanya jam 10 ada → 1 jam tanpa data.
        var k = BuatKegiatan(Jam(9).AddMinutes(30), Jam(11));
        var hasil = Perencana(_ => LevelRisiko.Aman).CekBentrok(k, BuatLokasi(), [Cuaca(Jam(10))]);
        Assert.False(hasil.DataLengkap);
        Assert.Equal(1, hasil.JamTanpaData);
        // 09.00–10.30 butuh jam 09 dan 10 (jam 10 sebagian).
        var k2 = BuatKegiatan(Jam(9), Jam(10).AddMinutes(30));
        var lengkap = Perencana(_ => LevelRisiko.Aman).CekBentrok(k2, BuatLokasi(), Rentang(9, 11));
        Assert.True(lengkap.DataLengkap);
    }

    [Fact]
    public void DalamRuang_TidakDinilai_DataLengkapTanpaJamHilang()
    {
        var hasil = Perencana(_ => LevelRisiko.Bahaya).CekBentrok(BuatKegiatan(Jam(9), Jam(11), luarRuang: false), BuatLokasi(), []);
        Assert.True(hasil.DataLengkap);
        Assert.Equal(0, hasil.JamTanpaData);
    }

    [Fact]
    public void DataTakUrut_TetapBenar()
    {
        var data = Rentang(6, 18);
        data.Reverse();
        var hasil = Perencana(LevelPadaJam(LevelRisiko.Bahaya, 10)).CekBentrok(BuatKegiatan(Jam(9), Jam(12)), BuatLokasi(), data);
        Assert.True(hasil.Bentrok);
        Assert.Equal([Jam(9), Jam(10), Jam(11)], hasil.SemuaJam.Select(j => j.Waktu));
    }

    [Fact]
    public void Terpadu_CuacaNyata_Terik_Bentrok()
    {
        // 36°C/70% → HI ≈ 54 (Bahaya Ekstrem) dengan penilai asli.
        var data = Enumerable.Range(6, 12).Select(j => Cuaca(Jam(j), 36, 70)).ToList();
        var hasil = new PerencanaKegiatan(PenilaiRisiko.Bawaan()).CekBentrok(BuatKegiatan(Jam(9), Jam(11)), BuatLokasi(), data);
        Assert.True(hasil.Bentrok);
        Assert.Equal(LevelRisiko.BahayaEkstrem, hasil.LevelTertinggi);
    }
}

public class SarankanJamAmanTests
{
    private static PerencanaKegiatan Perencana(Func<DateTime, LevelRisiko> level) => new(PenilaiPalsu(level));

    private static Func<DateTime, LevelRisiko> BahayaPada(Func<DateTime, bool> buruk) =>
        w => buruk(w) ? LevelRisiko.Bahaya : LevelRisiko.Waspada;

    [Fact]
    public void Ditemukan_JendelaPertamaSetelahJamBuruk()
    {
        // Jam 09–13 buruk; kegiatan 2 jam; mulai cari 10.00 → jendela pertama 14.00.
        var p = Perencana(BahayaPada(w => w.Hour is >= 9 and <= 13));
        var k = BuatKegiatan(Jam(10), Jam(12));
        Assert.Equal(Jam(14), p.SarankanJamAman(k, BuatLokasi(), Rentang(5, 21), Jam(10)));
    }

    [Fact]
    public void JamMulaiCariSendiriAman_Dikembalikan()
    {
        var p = Perencana(_ => LevelRisiko.Aman);
        Assert.Equal(Jam(8), p.SarankanJamAman(BuatKegiatan(Jam(8), Jam(10)), BuatLokasi(), Rentang(5, 21), Jam(8)));
    }

    [Fact]
    public void Waspada_Diterima_SangatWaspada_Ditolak()
    {
        var p = Perencana(w => w.Hour == 8 ? LevelRisiko.SangatWaspada : LevelRisiko.Waspada);
        Assert.Equal(Jam(9), p.SarankanJamAman(BuatKegiatan(Jam(8), Jam(9)), BuatLokasi(), Rentang(5, 21), Jam(8)));
    }

    [Fact]
    public void LevelEfektif_Dipakai_BukanLevelDasar()
    {
        // Dasar Waspada tapi sekolah rentan → efektif Sangat Waspada; tidak ada jam aman.
        var p = Perencana(_ => LevelRisiko.Waspada);
        Assert.Null(p.SarankanJamAman(BuatKegiatan(Jam(8), Jam(9)), BuatLokasi(JenisLokasi.Sekolah, 10), Rentang(5, 21), Jam(8)));
    }

    [Fact]
    public void TidakAdaJendela_Null()
    {
        var p = Perencana(_ => LevelRisiko.Bahaya);
        Assert.Null(p.SarankanJamAman(BuatKegiatan(Jam(9), Jam(11)), BuatLokasi(), Rentang(5, 21), Jam(9)));
    }

    [Fact]
    public void JendelaTerlaluPendek_Null()
    {
        // Hanya jam 15–16 aman (2 jam), kegiatan butuh 3 jam.
        var p = Perencana(BahayaPada(w => w.Hour is < 15 or > 16));
        Assert.Null(p.SarankanJamAman(BuatKegiatan(Jam(9), Jam(12)), BuatLokasi(), Rentang(5, 21), Jam(9)));
    }

    [Fact]
    public void DurasiDibulatkanKeAtas()
    {
        // 09.00–10.30 = 2 jam; hanya 1 jam aman berurutan di 15.00 → null; 2 jam aman di 18–19 → 18.00.
        var p = Perencana(BahayaPada(w => !(w.Hour == 15 || w.Hour is 18 or 19)));
        var k = BuatKegiatan(Jam(9), Jam(10).AddMinutes(30));
        Assert.Equal(2, k.DurasiJam);
        Assert.Equal(Jam(18), p.SarankanJamAman(k, BuatLokasi(), Rentang(5, 21), Jam(9)));
    }

    [Fact]
    public void MulaiCariSebelumJamOperasional_MajuKe0500()
    {
        var p = Perencana(_ => LevelRisiko.Aman);
        Assert.Equal(Jam(5), p.SarankanJamAman(BuatKegiatan(Jam(9), Jam(10)), BuatLokasi(), Rentang(0, 24), Jam(2)));
    }

    [Fact]
    public void DataSebelum0500_Dilewati()
    {
        var p = Perencana(w => w.Hour < 5 ? LevelRisiko.Aman : LevelRisiko.Bahaya);
        Assert.Null(p.SarankanJamAman(BuatKegiatan(Jam(9), Jam(10)), BuatLokasi(), Rentang(0, 24), Jam(0)));
    }

    [Fact]
    public void SelesaiTepat2100_Diterima()
    {
        // Hanya jam 18–20 aman; kegiatan 3 jam → 18.00–21.00 pas di batas.
        var p = Perencana(BahayaPada(w => w.Hour is < 18 or > 20));
        Assert.Equal(Jam(18), p.SarankanJamAman(BuatKegiatan(Jam(9), Jam(12)), BuatLokasi(), Rentang(0, 24), Jam(9)));
    }

    [Fact]
    public void SelesaiLewat2100_Ditolak_PindahKeHariBerikutnya()
    {
        // Hari 0: aman hanya jam 19–21 (3 jam, akan selesai 22.00 → melewati 21.00). Hari 1: semua aman → 05.00.
        var p = Perencana(w => w.Date == Hari0 && w.Hour is < 19 or > 21 ? LevelRisiko.Bahaya : LevelRisiko.Waspada);
        var data = Rentang(0, 24).Concat(Rentang(0, 24, hari: 1)).ToList();
        Assert.Equal(Jam(5, 1), p.SarankanJamAman(BuatKegiatan(Jam(9), Jam(12)), BuatLokasi(), data, Jam(9)));
    }

    [Fact]
    public void CelahData_JendelaTidakBerturut_Ditolak()
    {
        // Jam 10 hilang: jendela 3 jam (9,11,12) tidak berturut-turut; yang sah baru 11–13.
        var data = Rentang(5, 21).Where(c => c.Waktu.Hour != 10).ToList();
        var p = Perencana(_ => LevelRisiko.Aman);
        Assert.Equal(Jam(11), p.SarankanJamAman(BuatKegiatan(Jam(9), Jam(12)), BuatLokasi(), data, Jam(8)));
    }

    [Fact]
    public void CelahData_TidakAdaJendelaBerturut_Null()
    {
        // Hanya jam 8, 10, 12, 14 tersedia (selang-seling): kegiatan 2 jam tak pernah muat.
        var data = new[] { 8, 10, 12, 14 }.Select(j => Cuaca(Jam(j))).ToList();
        var p = Perencana(_ => LevelRisiko.Aman);
        Assert.Null(p.SarankanJamAman(BuatKegiatan(Jam(9), Jam(11)), BuatLokasi(), data, Jam(8)));
    }

    [Fact]
    public void LintasHari_DitemukanHariKetiga()
    {
        var p = Perencana(w => w.Date < Hari0.AddDays(2) ? LevelRisiko.Bahaya : (w.Hour == 6 ? LevelRisiko.Waspada : LevelRisiko.Bahaya));
        var data = Enumerable.Range(0, 5).SelectMany(h => Rentang(0, 24, h)).ToList();
        Assert.Equal(Jam(6, 2), p.SarankanJamAman(BuatKegiatan(Jam(9), Jam(10)), BuatLokasi(), data, Jam(9)));
    }

    [Fact]
    public void LebihDariTujuhHari_Null()
    {
        // Jam aman baru muncul pada hari ke-8 (mulaiCari + 7 hari = batas eksklusif).
        var p = Perencana(w => w.Date >= Hari0.AddDays(7) ? LevelRisiko.Aman : LevelRisiko.Bahaya);
        var data = Enumerable.Range(0, 9).SelectMany(h => Rentang(0, 24, h)).ToList();
        Assert.Null(p.SarankanJamAman(BuatKegiatan(Jam(9), Jam(10)), BuatLokasi(), data, Jam(0)));
    }

    [Fact]
    public void BatasTujuhHari_JendelaTepatPlusTujuhHariJam0600_Null()
    {
        // mulaiCari 06.00; satu-satunya jam aman tepat +7 hari 06.00 (batas eksklusif) → null.
        var p = Perencana(w => w == Jam(6, 7) ? LevelRisiko.Aman : LevelRisiko.Bahaya);
        var data = Enumerable.Range(0, 9).SelectMany(h => Rentang(0, 24, h)).ToList();
        Assert.Null(p.SarankanJamAman(BuatKegiatan(Jam(9), Jam(10)), BuatLokasi(), data, Jam(6)));
    }

    [Fact]
    public void BatasTujuhHari_JendelaSatuJamSebelumBatas_Ditemukan()
    {
        // Kontrol positif: jam aman terakhir yang sah = +6 hari 20.00 (selesai 21.00, dalam jam operasional).
        var p = Perencana(w => w == Jam(20, 6) ? LevelRisiko.Aman : LevelRisiko.Bahaya);
        var data = Enumerable.Range(0, 9).SelectMany(h => Rentang(0, 24, h)).ToList();
        Assert.Equal(Jam(20, 6), p.SarankanJamAman(BuatKegiatan(Jam(9), Jam(10)), BuatLokasi(), data, Jam(6)));
    }

    [Fact]
    public void MulaiCariUtc_Ditolak()
    {
        var utc = DateTime.SpecifyKind(Jam(9), DateTimeKind.Utc);
        var ex = Assert.Throws<ArgumentException>(() =>
            Perencana(_ => LevelRisiko.Aman).SarankanJamAman(BuatKegiatan(Jam(9), Jam(10)), BuatLokasi(), Rentang(5, 21), utc));
        Assert.Contains("WIB lokal", ex.Message);
    }

    [Fact]
    public void HariKeTujuhMasihDicari()
    {
        // mulaiCari hari 0 00.00; hari ke-6 (indeks) 06.00 < batas → ditemukan.
        var p = Perencana(w => w.Date == Hari0.AddDays(6) && w.Hour == 6 ? LevelRisiko.Aman : LevelRisiko.Bahaya);
        var data = Enumerable.Range(0, 8).SelectMany(h => Rentang(0, 24, h)).ToList();
        Assert.Equal(Jam(6, 6), p.SarankanJamAman(BuatKegiatan(Jam(9), Jam(10)), BuatLokasi(), data, Jam(0)));
    }

    [Fact]
    public void MulaiCariSetengahJam_KandidatPertamaJamPenuhBerikutnya()
    {
        var p = Perencana(_ => LevelRisiko.Aman);
        Assert.Equal(Jam(10), p.SarankanJamAman(BuatKegiatan(Jam(9), Jam(10)), BuatLokasi(), Rentang(5, 21), Jam(9).AddMinutes(30)));
    }

    [Fact]
    public void DataKosong_Null() =>
        Assert.Null(Perencana(_ => LevelRisiko.Aman).SarankanJamAman(BuatKegiatan(Jam(9), Jam(10)), BuatLokasi(), [], Jam(9)));

    [Fact]
    public void DataTakUrutDanGanda_TetapBenar()
    {
        var data = Rentang(5, 21);
        data.AddRange(Rentang(5, 21));
        data.Reverse();
        var p = Perencana(BahayaPada(w => w.Hour < 12));
        Assert.Equal(Jam(12), p.SarankanJamAman(BuatKegiatan(Jam(9), Jam(11)), BuatLokasi(), data, Jam(5)));
    }
}
