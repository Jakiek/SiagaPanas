using System.Globalization;
using SiagaPanas.Core;
using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Model;
using SiagaPanas.Data;

namespace SiagaPanas.Api;

public static class Endpoint
{
    private const string Zona = "WIB (Asia/Jakarta, UTC+7)";
    private static readonly string[] NamaLevelTabel = ["Aman", "Waspada", "Sangat Waspada", "Bahaya", "Bahaya Ekstrem"];

    public static string NamaLevel(LevelRisiko l) => NamaLevelTabel[(int)l];

    private static string Sumber(SumberData s) => s switch
    {
        SumberData.Langsung => "langsung",
        SumberData.Cache => "cache",
        _ => "data_contoh",
    };

    private static double Bulat1(double v) => Math.Round(v, 1, MidpointRounding.AwayFromZero);

    private static IResult Salah(string pesan) => Results.Json(new GalatRespons(pesan), statusCode: 400);

    public static void PetakanApi(this WebApplication app)
    {
        var api = app.MapGroup("/api").WithTags("SiagaPanas");

        api.MapGet("/kesehatan", async (ISumberReferensi sumber, CancellationToken ct) =>
        {
            bool terhubung = await sumber.TerhubungAsync(ct);
            string versi = typeof(Endpoint).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";
            return Results.Ok(new KesehatanRespons("ok", WaktuWib.Sekarang(), versi, terhubung ? "terhubung" : "tidak tersedia"));
        }).WithSummary("Status dan waktu server");

        api.MapGet("/kota", async (ISumberReferensi sumber, CancellationToken ct) =>
        {
            var kota = await sumber.KotaAsync(ct);
            return Results.Ok(kota.Select(k => new KotaRespons(k.Id, k.Nama, k.Provinsi, k.Koordinat.Lat, k.Koordinat.Lon)));
        }).WithSummary("12 kota referensi");

        api.MapGet("/risiko", async (HttpRequest req, PabrikLayanan pabrik, CancellationToken ct) =>
        {
            var m = new Masukan(req.Query);
            double lat = m.Angka("lat", -90, 90), lon = m.Angka("lon", -180, 180);
            bool rentan = m.Boolean("rentan");
            int hari = m.Bulat("hari", 1, 16, 7);
            if (!m.Valid) return Salah(m.Pesan);

            // Lokasi ad hoc netral (tempat kerja); rentan=true menambah 1 kelompok Anak sehingga level efektif naik 1 jika dasar >= Waspada.
            var lokasi = Lokasi.Buat(JenisLokasi.TempatKerja, 0, "Titik API", new Koordinat(lat, lon), null);
            if (rentan) lokasi.AturKelompokRentan([new KelompokRentan(KategoriRentan.Anak, 1)]);

            var layanan = await pabrik.RisikoAsync(ct);
            var hasil = await layanan.PrakiraanRisikoAsync(lokasi, null, hari, ct);
            var jam = hasil.Prakiraan.PerJam.Zip(hasil.Penilaian, (c, p) => new JamRisiko(p.Waktu, c.SuhuC, c.Kelembapan,
                Bulat1(p.NilaiC), (int)p.LevelDasar, (int)p.LevelEfektif, NamaLevel(p.LevelEfektif), p.AksiSingkat)).ToList();
            return Results.Ok(new RisikoRespons(lat, lon, rentan, Zona, Sumber(hasil.Prakiraan.Sumber), hasil.Prakiraan.DiambilPada, jam));
        }).WithSummary("Prakiraan risiko panas (heat index) per jam");

        api.MapGet("/wbgt", async (HttpRequest req, PabrikLayanan pabrik, CancellationToken ct) =>
        {
            var m = new Masukan(req.Query);
            double lat = m.Angka("lat", -90, 90), lon = m.Angka("lon", -180, 180);
            var profil = m.Profil() ?? ProfilPeserta.BelumTerlatih; // bawaan konservatif
            int hari = m.Bulat("hari", 1, 16, 7);
            if (!m.Valid) return Salah(m.Pesan);

            var sekarang = WaktuWib.Sekarang();
            var lokasi = Lokasi.Buat(JenisLokasi.Olahraga, 0, "Titik API", new Koordinat(lat, lon), null);
            var kegiatan = new Kegiatan(0, 0, "Olahraga API", sekarang, sekarang.AddHours(1), Intensitas.Sedang, true,
                JenisOlahraga.Lainnya, profil);

            var layanan = await pabrik.RisikoAsync(ct);
            var hasil = await layanan.PrakiraanRisikoAsync(lokasi, kegiatan, hari, ct);
            var jam = hasil.Prakiraan.PerJam.Zip(hasil.Penilaian, (c, p) => new JamWbgt(p.Waktu, c.SuhuC, c.Kelembapan,
                Bulat1(p.NilaiC), (int)p.LevelDasar, (int)p.LevelEfektif, NamaLevel(p.LevelEfektif), p.AksiSingkat)).ToList();
            return Results.Ok(new WbgtRespons(lat, lon, KodeDb.KeDb(profil), Zona, Sumber(hasil.Prakiraan.Sumber), hasil.Prakiraan.DiambilPada, jam));
        }).WithSummary("sWBGT per jam beserta aksi");

        api.MapGet("/jam-aman", async (HttpRequest req, PabrikLayanan pabrik, CancellationToken ct) =>
        {
            var m = new Masukan(req.Query);
            double lat = m.Angka("lat", -90, 90), lon = m.Angka("lon", -180, 180);
            int durasi = m.Bulat("durasi_jam", 1, 12, 2);
            var profil = m.Profil();
            var mulai = m.Mulai(WaktuWib.Sekarang());
            if (!m.Valid) return Salah(m.Pesan);

            bool olahraga = profil is not null;
            var lokasi = Lokasi.Buat(olahraga ? JenisLokasi.Olahraga : JenisLokasi.TempatKerja, 0, "Titik API", new Koordinat(lat, lon), null);
            var kegiatan = new Kegiatan(0, 0, "Kegiatan API", mulai, mulai.AddHours(durasi), Intensitas.Sedang, true,
                olahraga ? JenisOlahraga.Lainnya : null, profil);

            var layanan = await pabrik.RisikoAsync(ct);
            var aman = await layanan.SarankanJamAmanAsync(kegiatan, lokasi, mulai, ct);
            return Results.Ok(aman is { } t
                ? new JamAmanRespons(t.ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture),
                    $"Jam aman terdekat: {t:yyyy-MM-dd} pukul {t:HH.mm} WIB selama {durasi} jam.")
                : new JamAmanRespons(null, "Tidak ada jam aman dalam 7 hari; pindahkan ke dalam ruang"));
        }).WithSummary("Saran jam aman terdekat");

        api.MapGet("/jelajah", async (ISumberReferensi sumber, PabrikLayanan pabrik, CancellationToken ct) =>
        {
            var kota = await sumber.KotaAsync(ct);
            var peringkat = await pabrik.Jelajah.PeringkatAsync(kota, ct);
            return Results.Ok(new JelajahRespons(Zona, peringkat.Select(p => new PeringkatRespons(p.Peringkat, p.Kota.Id,
                p.Kota.Nama, p.Kota.Provinsi, p.Kota.Koordinat.Lat, p.Kota.Koordinat.Lon, Bulat1(p.HeatIndexMaksC),
                (int)p.LevelMaks, NamaLevel(p.LevelMaks), p.HariTerpanas,
                p.HarianMaks.Select(h => new HarianRespons(h.Tanggal, Bulat1(h.HiMaksC))).ToList())).ToList()));
        }).WithSummary("Peringkat risiko 12 kota minggu ini");
    }

    /// <summary>Middleware galat: cuaca/database -> 503, lainnya -> 500 generik dan dicatat.</summary>
    public static void PakaiPenangananGalat(this WebApplication app) => app.Use(async (ctx, next) =>
    {
        try { await next(); }
        catch (OperationCanceledException) when (ctx.RequestAborted.IsCancellationRequested) { }
        catch (Exception ex) when (!ctx.Response.HasStarted)
        {
            int kode;
            string pesan;
            switch (ex)
            {
                case GalatCuacaException or ReferensiTidakTersediaException or GalatDataException:
                    kode = 503; pesan = ex.Message; break;
                default:
                    kode = 500; pesan = "Terjadi kesalahan pada server."; break;
            }
            if (kode == 500) PencatatGalat.Catat(ctx.Request.Path, ex);
            ctx.Response.Clear();
            ctx.Response.StatusCode = kode;
            await ctx.Response.WriteAsJsonAsync(new GalatRespons(pesan));
        }
    });
}
