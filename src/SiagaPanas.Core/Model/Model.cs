namespace SiagaPanas.Core.Model;

public record Koordinat
{
    public double Lat { get; }
    public double Lon { get; }
    public Koordinat(double lat, double lon)
    {
        if (lat is < -90 or > 90) throw new ArgumentOutOfRangeException(nameof(lat));
        if (lon is < -180 or > 180) throw new ArgumentOutOfRangeException(nameof(lon));
        Lat = lat; Lon = lon;
    }
}

public enum LevelRisiko { Aman = 0, Waspada = 1, SangatWaspada = 2, Bahaya = 3, BahayaEkstrem = 4 }

public record PembacaanCuaca(DateTime Waktu, double SuhuC, double Kelembapan, double? SuhuSemuC);

public record PenilaianRisiko(DateTime Waktu, double HeatIndexC, LevelRisiko LevelDasar, LevelRisiko LevelEfektif);

public abstract class Lokasi
{
    private string _nama = "";
    public string Nama
    {
        get => _nama;
        set => _nama = string.IsNullOrWhiteSpace(value) || value.Length > 80
            ? throw new ArgumentException("Nama lokasi 1–80 karakter") : value.Trim();
    }
    public Koordinat Koordinat { get; }
    public bool PunyaKelompokRentan { get; set; }

    protected Lokasi(string nama, Koordinat koordinat) { Nama = nama; Koordinat = koordinat; }

    public abstract IReadOnlyList<string> RekomendasiUntuk(LevelRisiko level);
    public virtual int PenyesuaianLevel(bool kegiatanBeratLuarRuang) =>
        PunyaKelompokRentan || kegiatanBeratLuarRuang ? 1 : 0;
}

public class Sekolah(string nama, Koordinat k) : Lokasi(nama, k)
{
    public override IReadOnlyList<string> RekomendasiUntuk(LevelRisiko level) => level switch
    {
        >= LevelRisiko.Bahaya => ["Pindahkan upacara/olahraga ke dalam ruang", "Sediakan air minum tiap kelas"],
        >= LevelRisiko.Waspada => ["Ingatkan siswa minum air", "Batasi kegiatan di bawah matahari langsung"],
        _ => ["Kegiatan normal"]
    };
}

public class Puskesmas(string nama, Koordinat k) : Lokasi(nama, k)
{
    public override IReadOnlyList<string> RekomendasiUntuk(LevelRisiko level) => level switch
    {
        >= LevelRisiko.Bahaya => ["Siapkan ruang pendingin & oralit", "Prioritaskan pasien lansia/ibu hamil"],
        >= LevelRisiko.Waspada => ["Pantau keluhan terkait panas"],
        _ => ["Layanan normal"]
    };
}

public class TempatKerja(string nama, Koordinat k) : Lokasi(nama, k)
{
    public override IReadOnlyList<string> RekomendasiUntuk(LevelRisiko level) => level switch
    {
        >= LevelRisiko.Bahaya => ["Istirahat 15 menit tiap jam di tempat teduh", "Geser pekerjaan berat ke pagi"],
        >= LevelRisiko.Waspada => ["Sediakan air minum di lokasi kerja"],
        _ => ["Kerja normal"]
    };
    // Pekerja lapangan selalu terpapar: kegiatan berat menambah 1 level walau tanpa kelompok rentan.
    public override int PenyesuaianLevel(bool kegiatanBeratLuarRuang) =>
        kegiatanBeratLuarRuang ? 1 : base.PenyesuaianLevel(false);
}
