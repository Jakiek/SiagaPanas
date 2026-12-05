namespace SiagaPanas.Core.Model;

// Data immutable (record) yang mengalir antar lapisan.

/// <summary>
/// Satu jam data cuaca. Waktu = awal jam (WIB, tanpa zona; Kind Utc ditolak dengan ArgumentException).
/// Divalidasi saat dibuat dan saat <c>with</c>: SuhuC terbatas −50..70 °C, Kelembapan 0..100 %, semuanya angka hingga
/// (bukan NaN/Infinity), termasuk SuhuSemuC dan IndeksUv bila terisi. Di luar itu ArgumentOutOfRangeException.
/// Pembuat data (parser, Data layer) harus melewati jam yang nilainya tidak valid, bukan menebaknya.
/// </summary>
/// <param name="RadiasiLangsung">Radiasi langsung normal (DNI, W/m²) rata-rata jam sebelumnya dari Open-Meteo; null = tidak diketahui.
/// Dipakai MetodeWbgt untuk memilih rumus siang (sWBGT) atau teduh.</param>
public record PembacaanCuaca(DateTime Waktu, double SuhuC, double Kelembapan, double? SuhuSemuC = null, double? IndeksUv = null,
    double? RadiasiLangsung = null)
{
    public const double SuhuMinC = -50.0;
    public const double SuhuMaksC = 70.0;

    private readonly DateTime _waktu = WaktuWib.PastikanLokal(Waktu, nameof(Waktu));
    private readonly double _suhuC = CekSuhu(SuhuC);
    private readonly double _kelembapan = CekKelembapan(Kelembapan);
    private readonly double? _suhuSemuC = CekHingga(SuhuSemuC, nameof(SuhuSemuC));
    private readonly double? _indeksUv = CekHingga(IndeksUv, nameof(IndeksUv));
    private readonly double? _radiasiLangsung = CekRadiasi(RadiasiLangsung);

    public DateTime Waktu { get => _waktu; init => _waktu = WaktuWib.PastikanLokal(value, nameof(Waktu)); }
    public double SuhuC { get => _suhuC; init => _suhuC = CekSuhu(value); }
    public double Kelembapan { get => _kelembapan; init => _kelembapan = CekKelembapan(value); }
    public double? SuhuSemuC { get => _suhuSemuC; init => _suhuSemuC = CekHingga(value, nameof(SuhuSemuC)); }
    public double? IndeksUv { get => _indeksUv; init => _indeksUv = CekHingga(value, nameof(IndeksUv)); }
    public double? RadiasiLangsung { get => _radiasiLangsung; init => _radiasiLangsung = CekRadiasi(value); }

    /// <summary>True jika pasangan suhu dan kelembapan boleh membentuk pembacaan (untuk memfilter data mentah).</summary>
    public static bool SuhuDanKelembapanValid(double suhuC, double rh) =>
        double.IsFinite(suhuC) && suhuC is >= SuhuMinC and <= SuhuMaksC && double.IsFinite(rh) && rh is >= 0 and <= 100;

    private static double CekSuhu(double suhuC) =>
        double.IsFinite(suhuC) && suhuC is >= SuhuMinC and <= SuhuMaksC
            ? suhuC
            : throw new ArgumentOutOfRangeException(nameof(SuhuC), suhuC, $"Suhu harus angka {SuhuMinC}–{SuhuMaksC} °C.");

    private static double CekKelembapan(double rh) =>
        double.IsFinite(rh) && rh is >= 0 and <= 100
            ? rh
            : throw new ArgumentOutOfRangeException(nameof(Kelembapan), rh, "Kelembapan harus angka 0–100 %.");

    private static double? CekRadiasi(double? nilai) =>
        nilai is null || (double.IsFinite(nilai.Value) && nilai.Value >= 0)
            ? nilai
            : throw new ArgumentOutOfRangeException(nameof(RadiasiLangsung), nilai, "Radiasi langsung harus angka ≥ 0 W/m².");

    private static double? CekHingga(double? nilai, string nama) =>
        nilai is null || double.IsFinite(nilai.Value)
            ? nilai
            : throw new ArgumentOutOfRangeException(nama, nilai, "Nilai harus angka hingga (bukan NaN/Infinity).");
}

/// <summary>Hasil penilaian satu jam. NilaiC = heat index atau perkiraan WBGT (°C) sesuai Metode.</summary>
public record PenilaianRisiko(DateTime Waktu, JenisMetode Metode, double NilaiC, LevelRisiko LevelDasar,
    LevelRisiko LevelEfektif, string? AksiSingkat = null);

/// <summary>Satu baris tabel ambang_wbgt: Level berlaku untuk MinC ≤ WBGT ≤ MaxC (keduanya inklusif, batas sebagaimana tercetak di sumber; MaxC null = tanpa batas atas).</summary>
public record AmbangWbgt(ProfilPeserta Profil, LevelRisiko Level, double MinC, double? MaxC, string AksiSingkat);

public record KotaReferensi(int Id, string Nama, string Provinsi, Koordinat Koordinat);

public record ItemChecklist(int LokasiId, DateOnly Tanggal, int AksiId, string Teks, bool Selesai,
    string? DicentangOleh, DateTime? WaktuCentang);

public record RingkasanBulanan(int LokasiId, int Tahun, int Bulan, IReadOnlyDictionary<LevelRisiko, int> HariPerLevel,
    int JumlahInsiden, int OrangTerdampak, int KegiatanDipindah, int KegiatanDibatalkan);
