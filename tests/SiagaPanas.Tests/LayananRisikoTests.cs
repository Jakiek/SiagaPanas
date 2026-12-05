using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Kontrak;
using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Model;
using SiagaPanas.Core.Penilaian;

namespace SiagaPanas.Tests;

public class LayananRisikoTests
{
    private sealed class RepoPalsu : IRepositoriCuaca
    {
        public int Upsert, Penilaian;
        public int? KegiatanIdTerakhir = -1;
        public Exception? Galat;
        public Task UpsertAsync(int lokasiId, IEnumerable<PembacaanCuaca> p, CancellationToken ct = default)
        { Upsert++; if (Galat is not null) throw Galat; return Task.CompletedTask; }
        public Task<IReadOnlyList<PembacaanCuaca>> TerakhirAsync(int lokasiId, DateTime dari, DateTime sampai, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<PembacaanCuaca>>([]);
        public Task SimpanPenilaianAsync(int lokasiId, int? kegiatanId, IEnumerable<PenilaianRisiko> p, CancellationToken ct = default)
        { Penilaian++; KegiatanIdTerakhir = kegiatanId; return Task.CompletedTask; }
    }

    private static readonly DateTime Sekarang = new(2026, 12, 7, 8, 0, 0);
    private static LayananRisiko Buat(IPenyediaCuaca c, IRepositoriCuaca? r = null, Action<Exception>? log = null) =>
        new(c, PenilaiRisiko.Bawaan(), r, log, () => Sekarang);

    [Fact]
    public async Task PrakiraanRisiko_MenilaiSetiapJam_HeatIndexUntukUmum()
    {
        var cuaca = new CuacaPalsu(_ => DataUji.Rentang(0, 24));
        var hasil = await Buat(cuaca).PrakiraanRisikoAsync(DataUji.BuatLokasi());
        Assert.Equal(24, hasil.Penilaian.Count);
        Assert.All(hasil.Penilaian, p => Assert.Equal(JenisMetode.HeatIndex, p.Metode));
    }

    [Fact]
    public async Task KegiatanOlahraga_MemakaiWbgt()
    {
        var kegiatan = DataUji.BuatKegiatan(DataUji.Jam(9), DataUji.Jam(11), olahraga: JenisOlahraga.Lari, profil: ProfilPeserta.BelumTerlatih);
        var hasil = await Buat(new CuacaPalsu()).PrakiraanRisikoAsync(DataUji.BuatLokasi(JenisLokasi.Olahraga), kegiatan);
        Assert.All(hasil.Penilaian, p => Assert.Equal(JenisMetode.Wbgt, p.Metode));
    }

    [Fact]
    public async Task Repo_UpsertDanPenilaianHeatIndex_HanyaUntukLangsung()
    {
        var repo = new RepoPalsu();
        var cuaca = new CuacaPalsu();
        var kegiatan = DataUji.BuatKegiatan(DataUji.Jam(9), DataUji.Jam(11), olahraga: JenisOlahraga.Lari);
        var layanan = Buat(cuaca, repo);

        await layanan.PrakiraanRisikoAsync(DataUji.BuatLokasi(), kegiatan);
        Assert.Equal(1, repo.Upsert);
        Assert.Equal(1, repo.Penilaian);
        Assert.Null(repo.KegiatanIdTerakhir); // penilaian disimpan sebagai heat index umum

        cuaca.Sumber = SumberData.Cache;
        await layanan.PrakiraanRisikoAsync(DataUji.BuatLokasi());
        cuaca.Sumber = SumberData.DataContoh;
        await layanan.PrakiraanRisikoAsync(DataUji.BuatLokasi());
        Assert.Equal(1, repo.Upsert);
        Assert.Equal(1, repo.Penilaian);
    }

    [Fact]
    public async Task GalatRepo_DitelanDanDicatat()
    {
        var repo = new RepoPalsu { Galat = new InvalidOperationException("db mati") };
        var dicatat = new List<Exception>();
        var hasil = await Buat(new CuacaPalsu(), repo, dicatat.Add).PrakiraanRisikoAsync(DataUji.BuatLokasi());
        Assert.Equal(24, hasil.Penilaian.Count);
        Assert.Equal("db mati", Assert.Single(dicatat).Message);
    }

    [Fact]
    public async Task KondisiSaatIni_DinilaiHeatIndex()
    {
        var cuaca = new CuacaPalsu(_ => [DataUji.Cuaca(DataUji.Jam(14), 36, 45)]);
        var h = await Buat(cuaca).KondisiSaatIniAsync(DataUji.BuatLokasi());
        Assert.Equal(36, h.Pembacaan.SuhuC);
        Assert.True(h.Penilaian.LevelDasar >= LevelRisiko.Bahaya);
    }

    [Fact]
    public void JamBerbahaya_FilterTanggalDanLevel()
    {
        var pen = new List<PenilaianRisiko>
        {
            new(DataUji.Jam(10), JenisMetode.HeatIndex, 33, LevelRisiko.SangatWaspada, LevelRisiko.SangatWaspada),
            new(DataUji.Jam(11), JenisMetode.HeatIndex, 30, LevelRisiko.Waspada, LevelRisiko.Waspada),
            new(DataUji.Jam(12), JenisMetode.HeatIndex, 41, LevelRisiko.Bahaya, LevelRisiko.Bahaya),
            new(DataUji.Jam(12, 1), JenisMetode.HeatIndex, 41, LevelRisiko.Bahaya, LevelRisiko.Bahaya),
        };
        var tgl = DateOnly.FromDateTime(DataUji.Hari0);
        Assert.Equal([DataUji.Jam(10), DataUji.Jam(12)], LayananRisiko.JamBerbahaya(pen, tgl).Select(p => p.Waktu));
        Assert.Equal([DataUji.Jam(12)], LayananRisiko.JamBerbahaya(pen, tgl, LevelRisiko.Bahaya).Select(p => p.Waktu));
    }

    [Fact]
    public async Task CekKegiatan_BentrokDanJumlahHariMencakupKegiatan()
    {
        // Besok 12.00–14.00 level Bahaya, lainnya aman.
        var cuaca = new CuacaPalsu(_ => Enumerable.Range(0, 48)
            .Select(j => DataUji.Cuaca(DataUji.Jam(j), j is >= 36 and < 38 ? 36 : 25, j is >= 36 and < 38 ? 45 : 50)).ToList());
        var kegiatan = DataUji.BuatKegiatan(DataUji.Jam(12, 1), DataUji.Jam(14, 1));
        var hasil = await Buat(cuaca).CekKegiatanAsync(kegiatan, DataUji.BuatLokasi());
        Assert.True(hasil.Bentrok);
        Assert.Equal(2, cuaca.Hari);
    }

    [Fact]
    public async Task SarankanJamAman_MengembalikanJamPertamaAman()
    {
        // 07.00–21.00 hari ini: 10.00–13.00 berbahaya, selebihnya aman.
        var cuaca = new CuacaPalsu(_ => Enumerable.Range(0, 24)
            .Select(j => DataUji.Cuaca(DataUji.Jam(j), j is >= 10 and < 14 ? 36 : 25, j is >= 10 and < 14 ? 45 : 50)).ToList());
        var kegiatan = DataUji.BuatKegiatan(DataUji.Jam(10), DataUji.Jam(12));
        var saran = await Buat(cuaca).SarankanJamAmanAsync(kegiatan, DataUji.BuatLokasi(), DataUji.Jam(10));
        Assert.Equal(DataUji.Jam(14), saran);
        Assert.InRange(cuaca.Hari, 8, 9);
    }
}
