using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Penilaian;

/// <summary>
/// Hasil cek bentrok kegiatan dengan prakiraan cuaca.
/// <para>
/// <b>Data tidak lengkap bukan "Aman".</b> <c>DataLengkap</c> false jika ada jam kegiatan luar ruang tanpa pembacaan cuaca;
/// <c>JamTanpaData</c> = jumlah jam (awal jam yang beririsan dengan [Mulai, Selesai)) tanpa pembacaan. Kegiatan dalam ruang tidak
/// dinilai, jadi DataLengkap true dan JamTanpaData 0. UI wajib menampilkan peringatan ketika DataLengkap false;
/// <c>Bentrok</c> false pada data tidak lengkap hanya berarti "tidak terbukti bentrok".
/// </para>
/// </summary>
public record HasilCekKegiatan(bool Bentrok, LevelRisiko LevelTertinggi, JenisMetode Metode,
    IReadOnlyList<PenilaianRisiko> JamBermasalah, IReadOnlyList<PenilaianRisiko> SemuaJam,
    bool DataLengkap, int JamTanpaData);

/// <summary>Cek bentrok kegiatan dan pencarian jam aman terdekat.</summary>
public sealed class PerencanaKegiatan(PenilaiRisiko penilai)
{
    private static readonly TimeSpan SatuJam = TimeSpan.FromHours(1);
    private const int JamOperasionalMulai = 5;
    private const int JamOperasionalSelesai = 21;
    private const int HariCariMaksimal = 7;

    private readonly PenilaiRisiko _penilai = penilai ?? throw new ArgumentNullException(nameof(penilai));

    /// <summary>
    /// Bentrok jika kegiatan luar ruang punya minimal satu jam berlevel efektif ≥ Sangat Waspada.
    /// Pembacaan Waktu = awal jam, mencakup [Waktu, Waktu + 1 jam); jam dihitung jika beririsan dengan [Mulai, Selesai).
    /// Kegiatan dalam ruang tidak dinilai: tidak pernah bentrok dan SemuaJam kosong.
    /// Jam tanpa pembacaan dilaporkan lewat <see cref="HasilCekKegiatan.DataLengkap"/> dan <see cref="HasilCekKegiatan.JamTanpaData"/>.
    /// </summary>
    public HasilCekKegiatan CekBentrok(Kegiatan kegiatan, Lokasi lokasi, IReadOnlyList<PembacaanCuaca> perJam)
    {
        ArgumentNullException.ThrowIfNull(kegiatan);
        ArgumentNullException.ThrowIfNull(lokasi);
        ArgumentNullException.ThrowIfNull(perJam);
        var metode = _penilai.MetodeUntuk(kegiatan).Jenis;

        if (!kegiatan.LuarRuang)
            return new HasilCekKegiatan(false, LevelRisiko.Aman, metode, [], [], true, 0);

        var dalamRentang = perJam.Where(p => p.Waktu < kegiatan.Selesai && p.Waktu + SatuJam > kegiatan.Mulai)
            .OrderBy(p => p.Waktu).ToList();
        var semua = _penilai.NilaiSemua(dalamRentang, lokasi, kegiatan);
        var bermasalah = semua.Where(x => x.LevelEfektif >= LevelRisiko.SangatWaspada).ToList();
        var tertinggi = semua.Count == 0 ? LevelRisiko.Aman : semua.Max(x => x.LevelEfektif);

        // Jam yang diharapkan = awal-awal jam yang beririsan dengan [Mulai, Selesai); bandingkan dengan pembacaan yang ada.
        var ada = dalamRentang.Select(p => p.Waktu).ToHashSet();
        int tanpaData = 0;
        for (var jam = kegiatan.Mulai.Date.AddHours(kegiatan.Mulai.Hour); jam < kegiatan.Selesai; jam = jam.AddHours(1))
            if (!ada.Contains(jam)) tanpaData++;
        return new HasilCekKegiatan(bermasalah.Count > 0, tertinggi, metode, bermasalah, semua, tanpaData == 0, tanpaData);
    }

    /// <summary>
    /// Jam mulai pertama (≥ mulaiCari, dalam 7 hari) yang membuat seluruh DurasiJam jam berturut-turut
    /// berlevel efektif ≤ Waspada, dengan mulai dan selesai di dalam 05.00–21.00 hari yang sama.
    /// Pembacaan harus berurutan per jam; celah data membatalkan jendela. Null jika tidak ada
    /// (UI menyarankan pindah ke dalam ruang). Tidak memeriksa LuarRuang: pemanggil menentukan perlunya.
    /// </summary>
    public DateTime? SarankanJamAman(Kegiatan kegiatan, Lokasi lokasi, IReadOnlyList<PembacaanCuaca> perJam, DateTime mulaiCari)
    {
        ArgumentNullException.ThrowIfNull(kegiatan);
        ArgumentNullException.ThrowIfNull(lokasi);
        ArgumentNullException.ThrowIfNull(perJam);
        WaktuWib.PastikanLokal(mulaiCari, nameof(mulaiCari));
        int durasi = kegiatan.DurasiJam;
        if (durasi < 1) return null;

        DateTime batas = mulaiCari.AddDays(HariCariMaksimal);
        var urut = perJam.GroupBy(p => p.Waktu).Select(g => g.First()).OrderBy(p => p.Waktu).ToList();
        var nilai = _penilai.NilaiSemua(urut, lokasi, kegiatan);

        for (int i = 0; i + durasi <= nilai.Count; i++)
        {
            var mulai = nilai[i].Waktu;
            if (mulai < mulaiCari) continue;
            if (mulai >= batas) break;
            if (!DalamJamOperasional(mulai, durasi)) continue;

            bool aman = true;
            for (int j = 0; j < durasi && aman; j++)
            {
                aman = nilai[i + j].Waktu == mulai.AddHours(j)               // berturut-turut, tanpa celah
                       && nilai[i + j].LevelEfektif <= LevelRisiko.Waspada;
            }
            if (aman) return mulai;
        }
        return null;
    }

    private static bool DalamJamOperasional(DateTime mulai, int durasiJam)
    {
        var selesai = mulai.AddHours(durasiJam);
        return mulai >= mulai.Date.AddHours(JamOperasionalMulai) && selesai <= mulai.Date.AddHours(JamOperasionalSelesai);
    }
}
