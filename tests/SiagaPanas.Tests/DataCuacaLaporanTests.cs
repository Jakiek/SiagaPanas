using Npgsql;
using SiagaPanas.Core.Model;
using SiagaPanas.Data;

namespace SiagaPanas.Tests;

public class DataCuacaLaporanTests
{
    private static DateTime Jam(int j, int hari = 0) => DataDb.Hari.AddDays(hari).AddHours(j);

    private static async Task<int> HitungPenilaianAsync(int lokasiId, int? kegiatanId)
    {
        await using var ds = NpgsqlDataSource.Create(DataDb.ConnectionString!);
        await using var cmd = ds.CreateCommand("SELECT count(*) FROM st_select_penilaian(@l, NULL, NULL, @k)");
        cmd.Parameters.Add(new NpgsqlParameter("l", NpgsqlTypes.NpgsqlDbType.Integer) { Value = lokasiId });
        cmd.Parameters.Add(new NpgsqlParameter("k", NpgsqlTypes.NpgsqlDbType.Integer) { Value = (object?)kegiatanId ?? DBNull.Value });
        return (int)(long)(await cmd.ExecuteScalarAsync())!;
    }

    [FaktaDb]
    public async Task Upsert_cuaca_idempoten_memperbarui_nilai_dan_menjaga_null()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih);
        PembacaanCuaca[] awal =
        [
            new(Jam(10), 30.5, 70, 35.2, 6.5),
            new(Jam(11), 31.0, 68),
            new(Jam(12), 32.0, 65, 38.0, 9.0),
        ];

        await db.Cuaca.UpsertAsync(l.Id, awal);
        await db.Cuaca.UpsertAsync(l.Id, awal); // ulang: tidak menggandakan
        var dibaca = await db.Cuaca.TerakhirAsync(l.Id, Jam(0), Jam(24));

        Assert.Equal(3, dibaca.Count);
        Assert.Equal(awal, dibaca);
        Assert.Null(dibaca[1].SuhuSemuC);
        Assert.Null(dibaca[1].IndeksUv);
        Assert.Equal(DateTimeKind.Unspecified, dibaca[0].Waktu.Kind);

        await db.Cuaca.UpsertAsync(l.Id, [new PembacaanCuaca(Jam(11), 33.3, 50, 40.0, 3.0)]);
        var diperbarui = await db.Cuaca.TerakhirAsync(l.Id, Jam(11), Jam(12)); // [11, 12)
        var satu = Assert.Single(diperbarui);
        Assert.Equal(33.3, satu.SuhuC);
        Assert.Equal(50, satu.Kelembapan);
        Assert.Equal(40.0, satu.SuhuSemuC);
        Assert.Equal(3, (await db.Cuaca.TerakhirAsync(l.Id, Jam(0), Jam(24))).Count);
    }

    [FaktaDb]
    public async Task Upsert_cuaca_kosong_tidak_melakukan_apa_apa_dan_waktu_ganda_dalam_satu_panggilan_terakhir_menang()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih);

        await db.Cuaca.UpsertAsync(l.Id, []);
        Assert.Empty(await db.Cuaca.TerakhirAsync(l.Id, Jam(0), Jam(24)));

        await db.Cuaca.UpsertAsync(l.Id, [new PembacaanCuaca(Jam(9), 28, 80), new PembacaanCuaca(Jam(9), 29, 75)]);
        var hasil = Assert.Single(await db.Cuaca.TerakhirAsync(l.Id, Jam(0), Jam(24)));
        Assert.Equal(29, hasil.SuhuC);
    }

    [FaktaDb]
    public async Task Cuaca_di_luar_batas_kelembapan_ditolak_sebagai_GalatData()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih);

        var galat = await Assert.ThrowsAsync<GalatDataException>(() =>
            db.Cuaca.UpsertAsync(l.Id, [new PembacaanCuaca(Jam(9), 28, 150)]));
        Assert.StartsWith("Data melanggar aturan", galat.Message);
    }

    [FaktaDb]
    public async Task SimpanPenilaian_idempoten_per_lokasi_kegiatan_waktu_dan_metode()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih, JenisLokasi.Olahraga);
        int kid = await db.Kegiatan.SimpanAsync(new Kegiatan(0, l.Id, "Lari", Jam(8), Jam(10), Intensitas.Sedang, true, JenisOlahraga.Lari, ProfilPeserta.Terlatih));

        PenilaianRisiko[] umum =
        [
            new(Jam(10), JenisMetode.HeatIndex, 41.2, LevelRisiko.Bahaya, LevelRisiko.Bahaya),
            new(Jam(11), JenisMetode.HeatIndex, 36.0, LevelRisiko.SangatWaspada, LevelRisiko.Bahaya),
        ];
        await db.Cuaca.SimpanPenilaianAsync(l.Id, null, umum);
        await db.Cuaca.SimpanPenilaianAsync(l.Id, kid, [new PenilaianRisiko(Jam(9), JenisMetode.Wbgt, 28.1, LevelRisiko.Bahaya, LevelRisiko.Bahaya, "abaikan")]);
        Assert.Equal(2, await HitungPenilaianAsync(l.Id, null));
        Assert.Equal(1, await HitungPenilaianAsync(l.Id, kid));

        // Penyegaran: pasangan (waktu, metode) yang sama diganti, bukan ditambah; ganda dalam satu panggilan: terakhir menang.
        await db.Cuaca.SimpanPenilaianAsync(l.Id, null,
        [
            new(Jam(10), JenisMetode.HeatIndex, 30.0, LevelRisiko.Waspada, LevelRisiko.Waspada),
            new(Jam(10), JenisMetode.HeatIndex, 31.0, LevelRisiko.Waspada, LevelRisiko.SangatWaspada),
        ]);
        Assert.Equal(2, await HitungPenilaianAsync(l.Id, null));
        Assert.Equal(1, await HitungPenilaianAsync(l.Id, kid));

        await db.Cuaca.SimpanPenilaianAsync(l.Id, null, []); // kosong: tidak menghapus apa pun
        Assert.Equal(2, await HitungPenilaianAsync(l.Id, null));
    }

    [FaktaDb]
    public async Task Penilaian_dengan_level_efektif_di_bawah_dasar_ditolak()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih);

        var galat = await Assert.ThrowsAsync<GalatDataException>(() =>
            db.Cuaca.SimpanPenilaianAsync(l.Id, null, [new PenilaianRisiko(Jam(9), JenisMetode.HeatIndex, 40, LevelRisiko.Bahaya, LevelRisiko.Aman)]));
        Assert.StartsWith("Data melanggar aturan", galat.Message);
    }

    [FaktaDb]
    public async Task Ringkasan_bulanan_menghitung_hari_per_level_tertinggi_insiden_dan_kegiatan()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih);

        // Mei 2031: tgl 10 maksimum level 3 (Bahaya); tgl 11 maksimum level 1 (Waspada); tgl 12 level 0 (Aman).
        await db.Cuaca.SimpanPenilaianAsync(l.Id, null,
        [
            new(Jam(9), JenisMetode.HeatIndex, 30, LevelRisiko.Waspada, LevelRisiko.Waspada),
            new(Jam(13), JenisMetode.HeatIndex, 42, LevelRisiko.Bahaya, LevelRisiko.Bahaya),
            new(Jam(13, 1), JenisMetode.HeatIndex, 28, LevelRisiko.Waspada, LevelRisiko.Waspada),
            new(Jam(13, 2), JenisMetode.HeatIndex, 20, LevelRisiko.Aman, LevelRisiko.Aman),
        ]);
        await db.Insiden.SimpanAsync(new Insiden(0, l.Id, Jam(14), KategoriInsiden.Pingsan, 2, "a"));
        await db.Insiden.SimpanAsync(new Insiden(0, l.Id, Jam(15), KategoriInsiden.Dehidrasi, 3, "b"));
        await db.Insiden.SimpanAsync(new Insiden(0, l.Id, Jam(15, 40), KategoriInsiden.Dehidrasi, 9, "bulan lain"));
        await db.Kegiatan.SimpanAsync(new Kegiatan(0, l.Id, "Dipindah", Jam(8), Jam(9), Intensitas.Ringan, true, status: StatusKegiatan.Dipindah));
        await db.Kegiatan.SimpanAsync(new Kegiatan(0, l.Id, "Batal 1", Jam(8), Jam(9), Intensitas.Ringan, true, status: StatusKegiatan.Dibatalkan));
        await db.Kegiatan.SimpanAsync(new Kegiatan(0, l.Id, "Batal 2", Jam(10), Jam(11), Intensitas.Ringan, true, status: StatusKegiatan.Dibatalkan));
        await db.Kegiatan.SimpanAsync(new Kegiatan(0, l.Id, "Normal", Jam(12), Jam(13), Intensitas.Ringan, true));

        var r = await db.Laporan.RingkasanBulananAsync(l.Id, 2031, 5);

        Assert.Equal(l.Id, r.LokasiId);
        Assert.Equal(2031, r.Tahun);
        Assert.Equal(5, r.Bulan);
        Assert.Equal(5, r.HariPerLevel.Count);
        Assert.Equal(1, r.HariPerLevel[LevelRisiko.Aman]);
        Assert.Equal(1, r.HariPerLevel[LevelRisiko.Waspada]);
        Assert.Equal(0, r.HariPerLevel[LevelRisiko.SangatWaspada]);
        Assert.Equal(1, r.HariPerLevel[LevelRisiko.Bahaya]);
        Assert.Equal(0, r.HariPerLevel[LevelRisiko.BahayaEkstrem]);
        Assert.Equal(2, r.JumlahInsiden);
        Assert.Equal(5, r.OrangTerdampak);
        Assert.Equal(1, r.KegiatanDipindah);
        Assert.Equal(2, r.KegiatanDibatalkan);
    }

    [FaktaDb]
    public async Task Ringkasan_bulan_tanpa_data_semuanya_nol_dan_bulan_tidak_valid_ditolak()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var l = await DataDb.BuatLokasiAsync(db, bersih);

        var kosong = await db.Laporan.RingkasanBulananAsync(l.Id, 2031, 5);
        Assert.All(kosong.HariPerLevel.Values, v => Assert.Equal(0, v));
        Assert.Equal(0, kosong.JumlahInsiden);
        Assert.Equal(0, kosong.OrangTerdampak);

        var galat = await Assert.ThrowsAsync<GalatDataException>(() => db.Laporan.RingkasanBulananAsync(l.Id, 2031, 13));
        Assert.Contains("tidak valid", galat.Message);
    }

    [FaktaDb]
    public async Task Ringkasan_lokasi_seed_memuat_hari_dari_data_demo_pada_bulan_ini()
    {
        await using var db = DataDb.Buka();
        var sekolah = (await db.Lokasi.SemuaAsync()).First(x => x is Sekolah);
        var hariIniWib = DateTime.UtcNow.AddHours(7);

        var bulanIni = await db.Laporan.RingkasanBulananAsync(sekolah.Id, hariIniWib.Year, hariIniWib.Month);

        // Seed membuat penilaian -1..+6 hari dari hari ini: paling sedikit satu hari jatuh di bulan ini.
        int totalHari = bulanIni.HariPerLevel.Values.Sum();
        Assert.InRange(totalHari, 1, DateTime.DaysInMonth(hariIniWib.Year, hariIniWib.Month));
    }
}
