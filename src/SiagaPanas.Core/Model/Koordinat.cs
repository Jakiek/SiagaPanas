namespace SiagaPanas.Core.Model;

/// <summary>Titik lintang/bujur; rentang divalidasi di konstruktor.</summary>
public record Koordinat
{
    public double Lat { get; }
    public double Lon { get; }

    public Koordinat(double lat, double lon)
    {
        if (double.IsNaN(lat) || lat is < -90 or > 90) throw new ArgumentOutOfRangeException(nameof(lat), "Lintang harus -90 sampai 90.");
        if (double.IsNaN(lon) || lon is < -180 or > 180) throw new ArgumentOutOfRangeException(nameof(lon), "Bujur harus -180 sampai 180.");
        Lat = lat;
        Lon = lon;
    }
}
