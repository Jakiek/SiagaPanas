using SiagaPanas.Core.Model;
using SiagaPanas.Core.Penilaian;

namespace SiagaPanas.Tests;

/// <summary>Pembantu pembuat data uji dan metode penilaian palsu.</summary>
internal static class DataUji
{
    public static readonly Koordinat Yogyakarta = new(-7.8, 110.4);

    /// <summary>Senin 7 Desember 2026, 00.00.</summary>
    public static readonly DateTime Hari0 = new(2026, 12, 7);

    public static DateTime Jam(int jam, int hari = 0) => Hari0.AddDays(hari).AddHours(jam);

    public static Lokasi BuatLokasi(JenisLokasi jenis = JenisLokasi.Sekolah, int jumlahRentan = 0)
    {
        var l = Lokasi.Buat(jenis, 1, "Lokasi Uji", Yogyakarta, null);
        if (jumlahRentan > 0) l.AturKelompokRentan([new KelompokRentan(KategoriRentan.Anak, jumlahRentan)]);
        return l;
    }

    public static Kegiatan BuatKegiatan(DateTime mulai, DateTime selesai, bool luarRuang = true,
        Intensitas intensitas = Intensitas.Sedang, JenisOlahraga? olahraga = null, ProfilPeserta? profil = null) =>
        new(1, 1, "Kegiatan Uji", mulai, selesai, intensitas, luarRuang, olahraga, profil);

    public static PembacaanCuaca Cuaca(DateTime waktu, double suhuC = 30, double rh = 70) => new(waktu, suhuC, rh);

    /// <summary>Pembacaan per jam dari jam awal sampai sebelum jam akhir pada hari tertentu.</summary>
    public static List<PembacaanCuaca> Rentang(int jamAwal, int jamAkhir, int hari = 0) =>
        Enumerable.Range(jamAwal, jamAkhir - jamAwal).Select(j => Cuaca(Jam(j, hari))).ToList();

    /// <summary>Penilai yang levelnya ditentukan fungsi atas waktu (dasar = diberikan; efektif lewat AturanLevel).</summary>
    public static PenilaiRisiko PenilaiPalsu(Func<DateTime, LevelRisiko> levelPerJam) =>
        new(new PemilihMetode(new MetodePalsu(JenisMetode.HeatIndex, levelPerJam), new MetodePalsu(JenisMetode.Wbgt, levelPerJam)));

    private sealed class MetodePalsu(JenisMetode jenis, Func<DateTime, LevelRisiko> level) : IMetodePenilaian
    {
        public JenisMetode Jenis => jenis;

        public PenilaianRisiko Nilai(PembacaanCuaca p, Lokasi lokasi, Kegiatan? kegiatan)
        {
            var dasar = level(p.Waktu);
            return new PenilaianRisiko(p.Waktu, jenis, 0, dasar, AturanLevel.Efektif(dasar, lokasi, kegiatan));
        }
    }
}
