using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Penilaian;

/// <summary>Tabel ambang WBGT cadangan, dipakai jika database tidak tersedia.</summary>
public static class AmbangWbgtBawaan
{
    // [placeholder: angka final per profil dari konsensus ACSM 2023 (docs/riset/wbgt-acsm-2023.md belum ada).
    //  Sementara memakai nilai sumber sekunder NSCA dari rancangan §6 untuk kedua profil:
    //  ≤27,8 normal; 27,9–30,0 batasi durasi; 30,1–32,2 sangat batasi; ≥32,3 batalkan.
    //  Batas dibuat menerus (MinC inklusif, MaxC eksklusif): 27,8 / 30,0 / 32,2, sehingga nilai tepat di batas
    //  masuk ke level yang lebih tinggi (konservatif).]
    public static IReadOnlyList<AmbangWbgt> Tabel { get; } = Buat();

    private static List<AmbangWbgt> Buat()
    {
        var hasil = new List<AmbangWbgt>();
        foreach (var profil in Enum.GetValues<ProfilPeserta>())
        {
            hasil.Add(new(profil, LevelRisiko.Aman, 0.0, 27.8, "Kegiatan normal; tetap sediakan air minum."));
            hasil.Add(new(profil, LevelRisiko.Waspada, 27.8, 30.0, "Batasi durasi dan beri jeda minum rutin."));
            hasil.Add(new(profil, LevelRisiko.SangatWaspada, 30.0, 32.2, "Batasi kegiatan berat; beri cooling break."));
            hasil.Add(new(profil, LevelRisiko.Bahaya, 32.2, null, "Batalkan atau pindahkan kegiatan ke dalam ruang."));
        }
        return hasil;
    }
}
