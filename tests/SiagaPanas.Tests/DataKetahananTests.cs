using SiagaPanas.Core.Model;
using SiagaPanas.Data.Postgres;

namespace SiagaPanas.Tests;

/// <summary>Uji ketahanan Data layer dari hasil review: panggilan bersamaan dan daftar putih nama fungsi.</summary>
public class DataKetahananTests
{
    [Theory]
    [InlineData("st_select_lokasi")]
    [InlineData("st_simpan_penilaian")]
    public void Daftar_putih_menerima_fungsi_yang_dipakai(string nama) =>
        SesiDb.PastikanFungsiAman(nama);

    [Theory]
    [InlineData("st_x\n")]          // '$' lama meloloskan baris baru di akhir
    [InlineData("pg_sleep")]        // lolos regex, tapi bukan fungsi SiagaPanas
    [InlineData("pg_terminate_backend")]
    [InlineData("st_select_lokasi; drop table pengguna")]
    [InlineData("ST_SELECT_LOKASI")]
    [InlineData("")]
    public void Daftar_putih_menolak_nama_lain(string nama) =>
        Assert.Throws<ArgumentException>(() => SesiDb.PastikanFungsiAman(nama));

    [FaktaDb]
    public async Task Simpan_penilaian_bersamaan_tidak_menggandakan_baris()
    {
        await using var db = DataDb.Buka();
        await using var bersih = new Pembersih();
        var lokasi = await DataDb.BuatLokasiAsync(db, bersih);

        PenilaianRisiko[] Batch(double nilai) => Enumerable.Range(0, 24)
            .Select(j => new PenilaianRisiko(DataDb.Hari.AddHours(j), JenisMetode.HeatIndex, nilai + j / 10.0,
                LevelRisiko.Waspada, LevelRisiko.SangatWaspada))
            .ToArray();

        for (int putaran = 0; putaran < 20; putaran++)
        {
            await Task.WhenAll(
                db.Cuaca.SimpanPenilaianAsync(lokasi.Id, null, Batch(30)),
                db.Cuaca.SimpanPenilaianAsync(lokasi.Id, null, Batch(31)));
        }

        await using var ds = Npgsql.NpgsqlDataSource.Create(DataDb.ConnectionString!);
        await using var cmd = ds.CreateCommand(
            "SELECT count(*), count(DISTINCT waktu) FROM penilaian_risiko WHERE lokasi_id = @l");
        cmd.Parameters.AddWithValue("l", lokasi.Id);
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        Assert.Equal(24L, r.GetInt64(0));
        Assert.Equal(24L, r.GetInt64(1));
    }
}
