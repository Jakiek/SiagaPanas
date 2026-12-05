namespace SiagaPanas.Core.Model;

/// <summary>Jumlah orang rentan di suatu lokasi untuk satu kategori.</summary>
public record KelompokRentan(KategoriRentan Kategori, int Jumlah)
{
    private readonly int _jumlah = CekJumlah(Jumlah);

    public int Jumlah
    {
        get => _jumlah;
        init => _jumlah = CekJumlah(value);
    }

    private static int CekJumlah(int jumlah) =>
        jumlah >= 0 ? jumlah : throw new ArgumentOutOfRangeException(nameof(jumlah), "Jumlah tidak boleh negatif.");
}

/// <summary>Baris katalog rekomendasi aksi (tabel aksi_rekomendasi).</summary>
public record AksiRekomendasi(int Id, JenisLokasi JenisLokasi, LevelRisiko Level, int Urutan, string Teks, string? Sumber);

/// <summary>Lokasi yang dipantau. Rekomendasi bawaan dan penyesuaian level berbeda per jenis (polimorfisme).</summary>
public abstract class Lokasi
{
    private string _nama = "";
    private List<KelompokRentan> _kelompokRentan = [];

    public int Id { get; set; }
    public abstract JenisLokasi Jenis { get; }
    public string? Alamat { get; set; }
    private Koordinat _koordinat = null!;

    public Koordinat Koordinat
    {
        get => _koordinat;
        set => _koordinat = value ?? throw new ArgumentNullException(nameof(value));
    }

    public string Nama
    {
        get => _nama;
        set
        {
            string? potong = value?.Trim();
            _nama = string.IsNullOrEmpty(potong) || potong.Length > 80
                ? throw new ArgumentException("Nama lokasi 1–80 karakter.", nameof(value))
                : potong;
        }
    }

    public IReadOnlyList<KelompokRentan> KelompokRentan => _kelompokRentan.AsReadOnly();

    /// <summary>True jika ada kelompok rentan dengan jumlah &gt; 0.</summary>
    public bool PunyaKelompokRentan => _kelompokRentan.Any(k => k.Jumlah > 0);

    protected Lokasi(int id, string nama, Koordinat koordinat, string? alamat)
    {
        ArgumentNullException.ThrowIfNull(koordinat);
        Id = id;
        Nama = nama;
        Koordinat = koordinat;
        Alamat = alamat;
    }

    /// <summary>Mengganti seluruh kelompok rentan. Satu kategori hanya boleh muncul sekali.</summary>
    public void AturKelompokRentan(IEnumerable<KelompokRentan> kelompok)
    {
        ArgumentNullException.ThrowIfNull(kelompok);
        var daftar = kelompok.ToList();
        if (daftar.Any(k => k is null)) throw new ArgumentException("Kelompok rentan tidak boleh null.", nameof(kelompok));
        if (daftar.Select(k => k.Kategori).Distinct().Count() != daftar.Count)
            throw new ArgumentException("Kategori kelompok rentan tidak boleh duplikat.", nameof(kelompok));
        _kelompokRentan = daftar;
    }

    /// <summary>Teks rekomendasi bawaan (cadangan jika katalog database kosong), 1–3 butir per level.</summary>
    protected abstract IReadOnlyList<string> RekomendasiBawaan(LevelRisiko level);

    /// <summary>Rekomendasi dari katalog untuk jenis dan level lokasi ini (urut Urutan); bawaan jika katalog tidak punya.</summary>
    public IReadOnlyList<string> RekomendasiUntuk(LevelRisiko level, IReadOnlyList<AksiRekomendasi> katalog)
    {
        ArgumentNullException.ThrowIfNull(katalog);
        var dariKatalog = katalog
            .Where(a => a.JenisLokasi == Jenis && a.Level == level)
            .OrderBy(a => a.Urutan)
            .Select(a => a.Teks)
            .ToList();
        return dariKatalog.Count > 0 ? dariKatalog : RekomendasiBawaan(level);
    }

    /// <summary>
    /// Tambahan level efektif (0 atau 1): 1 jika lokasi punya kelompok rentan, atau kegiatan luar ruang berintensitas berat.
    /// Penerapan hanya jika level dasar ≥ Waspada ada di AturanLevel.
    /// </summary>
    public virtual int PenyesuaianLevel(Kegiatan? kegiatan) =>
        PunyaKelompokRentan || kegiatan is { LuarRuang: true, Intensitas: Intensitas.Berat } ? 1 : 0;

    /// <summary>Pabrik: membuat subclass sesuai jenis.</summary>
    public static Lokasi Buat(JenisLokasi jenis, int id, string nama, Koordinat koordinat, string? alamat) => jenis switch
    {
        JenisLokasi.Sekolah => new Sekolah(id, nama, koordinat, alamat),
        JenisLokasi.Puskesmas => new Puskesmas(id, nama, koordinat, alamat),
        JenisLokasi.TempatKerja => new TempatKerja(id, nama, koordinat, alamat),
        JenisLokasi.Olahraga => new LokasiOlahraga(id, nama, koordinat, alamat),
        _ => throw new ArgumentException($"Jenis lokasi tidak dikenal: {jenis}.", nameof(jenis)),
    };
}

public sealed class Sekolah(int id, string nama, Koordinat koordinat, string? alamat = null)
    : Lokasi(id, nama, koordinat, alamat)
{
    public override JenisLokasi Jenis => JenisLokasi.Sekolah;

    protected override IReadOnlyList<string> RekomendasiBawaan(LevelRisiko level) => level switch
    {
        LevelRisiko.Aman => ["Kegiatan belajar dan olahraga berjalan normal."],
        LevelRisiko.Waspada => ["Ingatkan siswa membawa dan minum air.", "Batasi kegiatan lama di bawah matahari langsung."],
        LevelRisiko.SangatWaspada => ["Pindahkan upacara dan olahraga ke dalam ruang atau tempat teduh.", "Beri waktu minum tiap 20 menit."],
        LevelRisiko.Bahaya => ["Batalkan kegiatan luar ruang.", "Siapkan air minum di tiap kelas.", "Awasi siswa yang tampak lemas atau pusing."],
        _ => ["Hentikan semua kegiatan luar ruang.", "Siapkan ruang sejuk dan hubungi puskesmas jika ada gejala."],
    };
}

public sealed class Puskesmas(int id, string nama, Koordinat koordinat, string? alamat = null)
    : Lokasi(id, nama, koordinat, alamat)
{
    public override JenisLokasi Jenis => JenisLokasi.Puskesmas;

    protected override IReadOnlyList<string> RekomendasiBawaan(LevelRisiko level) => level switch
    {
        LevelRisiko.Aman => ["Layanan berjalan normal."],
        LevelRisiko.Waspada => ["Pantau keluhan pasien terkait panas.", "Sediakan air minum di ruang tunggu."],
        LevelRisiko.SangatWaspada => ["Siapkan oralit dan ruang tunggu yang sejuk.", "Prioritaskan lansia dan ibu hamil di antrean."],
        LevelRisiko.Bahaya => ["Aktifkan ruang pendingin.", "Prioritaskan pasien rentan.", "Siapkan tim untuk kasus kelelahan panas."],
        _ => ["Siaga kasus heat stroke.", "Koordinasi rujukan dengan rumah sakit.", "Imbau warga tidak keluar rumah."],
    };
}

public sealed class TempatKerja(int id, string nama, Koordinat koordinat, string? alamat = null)
    : Lokasi(id, nama, koordinat, alamat)
{
    public override JenisLokasi Jenis => JenisLokasi.TempatKerja;

    protected override IReadOnlyList<string> RekomendasiBawaan(LevelRisiko level) => level switch
    {
        LevelRisiko.Aman => ["Kerja berjalan normal."],
        LevelRisiko.Waspada => ["Sediakan air minum di lokasi kerja.", "Ingatkan pekerja minum teratur."],
        LevelRisiko.SangatWaspada => ["Beri istirahat di tempat teduh tiap jam.", "Geser pekerjaan berat ke pagi atau sore."],
        LevelRisiko.Bahaya => ["Istirahat 15 menit tiap jam di tempat teduh.", "Tunda pekerjaan berat di luar ruang.", "Pantau pekerja yang baru bertugas."],
        _ => ["Hentikan pekerjaan luar ruang.", "Siapkan pertolongan pertama untuk kelelahan panas."],
    };
}

public sealed class LokasiOlahraga(int id, string nama, Koordinat koordinat, string? alamat = null)
    : Lokasi(id, nama, koordinat, alamat)
{
    public override JenisLokasi Jenis => JenisLokasi.Olahraga;

    /// <summary>Kegiatan olahraga tidak ditambah level: ambang WBGT sudah dibedakan per profil peserta.</summary>
    public override int PenyesuaianLevel(Kegiatan? kegiatan) =>
        kegiatan is { AdalahOlahraga: true } ? 0 : base.PenyesuaianLevel(kegiatan);

    protected override IReadOnlyList<string> RekomendasiBawaan(LevelRisiko level) => level switch
    {
        LevelRisiko.Aman => ["Latihan dan pertandingan berjalan normal."],
        LevelRisiko.Waspada => ["Sediakan pos air minum.", "Ingatkan peserta minum sebelum haus."],
        LevelRisiko.SangatWaspada => ["Beri cooling break tiap 20–30 menit.", "Sediakan pos air minum dan tempat teduh.", "Persingkat durasi latihan."],
        LevelRisiko.Bahaya => ["Persingkat durasi dan turunkan intensitas.", "Beri cooling break dan pos air minum tambahan.", "Awasi peserta dengan gejala panas."],
        _ => ["Batalkan atau pindahkan kegiatan.", "Jika tetap jalan, wajib cooling break dan pos air minum."],
    };
}
