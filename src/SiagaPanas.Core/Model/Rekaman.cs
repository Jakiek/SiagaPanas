namespace SiagaPanas.Core.Model;

// Data immutable (record) yang mengalir antar lapisan.

/// <summary>Satu jam data cuaca. Waktu = awal jam (WIB, tanpa zona).</summary>
public record PembacaanCuaca(DateTime Waktu, double SuhuC, double Kelembapan, double? SuhuSemuC = null, double? IndeksUv = null);

/// <summary>Hasil penilaian satu jam. NilaiC = heat index atau sWBGT (°C) sesuai Metode.</summary>
public record PenilaianRisiko(DateTime Waktu, JenisMetode Metode, double NilaiC, LevelRisiko LevelDasar,
    LevelRisiko LevelEfektif, string? AksiSingkat = null);

/// <summary>Satu baris tabel ambang_wbgt: Level berlaku untuk MinC ≤ WBGT &lt; MaxC (MaxC null = tanpa batas atas).</summary>
public record AmbangWbgt(ProfilPeserta Profil, LevelRisiko Level, double MinC, double? MaxC, string AksiSingkat);

public record KotaReferensi(int Id, string Nama, string Provinsi, Koordinat Koordinat);

public record ItemChecklist(int LokasiId, DateOnly Tanggal, int AksiId, string Teks, bool Selesai,
    string? DicentangOleh, DateTime? WaktuCentang);

public record RingkasanBulanan(int LokasiId, int Tahun, int Bulan, IReadOnlyDictionary<LevelRisiko, int> HariPerLevel,
    int JumlahInsiden, int OrangTerdampak, int KegiatanDipindah, int KegiatanDibatalkan);
