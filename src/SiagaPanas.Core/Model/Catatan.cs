namespace SiagaPanas.Core.Model;

/// <summary>Insiden kesehatan akibat panas yang dicatat petugas.</summary>
public class Insiden
{
    private int _jumlahOrang;
    private string _tindakan = "";

    public const int TindakanMaksimal = 500;

    public int Id { get; set; }
    public int LokasiId { get; set; }
    public DateTime Waktu { get; set; }
    public KategoriInsiden Kategori { get; set; }
    public int? DicatatOleh { get; set; }

    public int JumlahOrang
    {
        get => _jumlahOrang;
        set => _jumlahOrang = value >= 1
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value), "Jumlah orang minimal 1.");
    }

    public string Tindakan
    {
        get => _tindakan;
        set => _tindakan = (value ?? "").Length <= TindakanMaksimal
            ? value ?? ""
            : throw new ArgumentException($"Tindakan paling banyak {TindakanMaksimal} karakter.", nameof(value));
    }

    public Insiden(int id, int lokasiId, DateTime waktu, KategoriInsiden kategori, int jumlahOrang,
        string tindakan, int? dicatatOleh = null)
    {
        Id = id;
        LokasiId = lokasiId;
        Waktu = waktu;
        Kategori = kategori;
        JumlahOrang = jumlahOrang;
        Tindakan = tindakan;
        DicatatOleh = dicatatOleh;
    }
}
