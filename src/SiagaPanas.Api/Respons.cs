namespace SiagaPanas.Api;

public record GalatRespons(string Galat);

public record KesehatanRespons(string Status, DateTime WaktuWib, string Versi, string Db);

public record KotaRespons(int Id, string Nama, string Provinsi, double Lat, double Lon);

public record JamRisiko(DateTime Waktu, double SuhuC, double Kelembapan, double HeatIndexC,
    int LevelDasar, int LevelEfektif, string NamaLevel, string? AksiSingkat);

public record RisikoRespons(double Lat, double Lon, bool Rentan, string ZonaWaktu, string SumberData,
    DateTimeOffset DiambilPada, IReadOnlyList<JamRisiko> Jam);

public record JamWbgt(DateTime Waktu, double SuhuC, double Kelembapan, double WbgtC,
    int LevelDasar, int LevelEfektif, string NamaLevel, string? AksiSingkat);

public record WbgtRespons(double Lat, double Lon, string Profil, string ZonaWaktu, string SumberData,
    DateTimeOffset DiambilPada, IReadOnlyList<JamWbgt> Jam);

public record JamAmanRespons(string? JamAman, string Pesan);

public record HarianRespons(DateOnly Tanggal, double HiMaksC);

public record PeringkatRespons(int Peringkat, int KotaId, string Kota, string Provinsi, double Lat, double Lon,
    double HeatIndexMaksC, int LevelMaks, string NamaLevel, DateOnly HariTerpanas, IReadOnlyList<HarianRespons> HarianMaks);

public record JelajahRespons(string ZonaWaktu, IReadOnlyList<PeringkatRespons> Peringkat);
