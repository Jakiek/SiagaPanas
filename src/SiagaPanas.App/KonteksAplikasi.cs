using System.Net.Http.Headers;
using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Geocoding;
using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Model;
using SiagaPanas.Core.Penilaian;
using SiagaPanas.Data;

namespace SiagaPanas.App;

/// <summary>
/// Satu objek yang memegang konfigurasi, basis data, dan layanan Core untuk seluruh UI. Halaman menerimanya lewat konstruktor.
/// Risiko/Cuaca/Jelajah diganti saat <see cref="PakaiDataContoh"/> berubah, jadi baca dari konteks setiap kali dipakai.
/// </summary>
public sealed class KonteksAplikasi
{
    // Satu HttpClient untuk seluruh proses (sengaja tidak di-Dispose: hidup selama aplikasi).
    private static readonly HttpClient Http = BuatHttp();

    private bool _pakaiDataContoh;

    public KonfigurasiAplikasi Konfigurasi { get; }
    public BasisData Db { get; }
    public PenilaiRisiko Penilai { get; }
    public IGeocoder Geocoder { get; }
    public LayananAkun Akun { get; }
    public IPenyediaCuaca Cuaca { get; private set; }
    public LayananRisiko Risiko { get; private set; }
    public LayananJelajah Jelajah { get; private set; }

    /// <summary>Pengguna yang sedang masuk; diisi Program setelah Dialog Masuk berhasil.</summary>
    public Pengguna? PenggunaAktif { get; set; }

    /// <summary>Dipanggil FormUtama; halaman memakai <see cref="BukaHalaman"/>.</summary>
    internal Action<HalamanId, object?>? Navigasi { get; set; }

    /// <summary>Dipicu (di thread UI) setelah penyedia cuaca diganti karena mode berubah.</summary>
    public event EventHandler? ModeBerubah;

    public bool PakaiDataContoh
    {
        get => _pakaiDataContoh;
        set
        {
            if (_pakaiDataContoh == value) return;
            _pakaiDataContoh = value;
            Konfigurasi.PakaiDataContoh = value;
            BangunUlangCuaca();
            ModeBerubah?.Invoke(this, EventArgs.Empty);
        }
    }

    private KonteksAplikasi(KonfigurasiAplikasi konfigurasi, BasisData db, PenilaiRisiko penilai)
    {
        Konfigurasi = konfigurasi;
        Db = db;
        Penilai = penilai;
        Geocoder = new OpenMeteoGeocoder(Http);
        Akun = new LayananAkun(db.Pengguna);
        _pakaiDataContoh = konfigurasi.PakaiDataContoh;
        (Cuaca, Risiko, Jelajah) = BuatLayananCuaca();
    }

    /// <summary>Membuat konteks: basis data, penilai (ambang WBGT dari DB; bawaan jika gagal), cuaca, dan layanan.</summary>
    public static async Task<KonteksAplikasi> BuatAsync(KonfigurasiAplikasi konfigurasi)
    {
        ArgumentNullException.ThrowIfNull(konfigurasi);
        var db = new BasisData(konfigurasi.ConnectionString);
        PenilaiRisiko penilai;
        try
        {
            var ambang = await db.Referensi.AmbangWbgtAsync();
            penilai = ambang.Count > 0 ? PenilaiRisiko.Dengan(ambang) : PenilaiRisiko.Bawaan();
        }
        catch (Exception ex)
        {
            PencatatGalat.Catat("Gagal memuat ambang WBGT; memakai tabel bawaan", ex);
            penilai = PenilaiRisiko.Bawaan();
        }
        return new KonteksAplikasi(konfigurasi, db, penilai);
    }

    /// <summary>Meminta FormUtama membuka halaman (mis. Dashboard membuka Jadwal untuk sebuah kegiatan). Tanpa FormUtama: tidak melakukan apa-apa.</summary>
    public void BukaHalaman(HalamanId id, object? parameter = null) => Navigasi?.Invoke(id, parameter);

    private void BangunUlangCuaca() => (Cuaca, Risiko, Jelajah) = BuatLayananCuaca();

    private (IPenyediaCuaca, LayananRisiko, LayananJelajah) BuatLayananCuaca()
    {
        IPenyediaCuaca cuaca = _pakaiDataContoh
            ? new DataContohCuaca()
            : new CachePenyediaCuaca(new OpenMeteoPenyediaCuaca(Http), new CacheBerkasCuaca(AppContext.BaseDirectory));
        var risiko = new LayananRisiko(cuaca, Penilai, Db.Cuaca, ex => PencatatGalat.Catat(ex));
        return (cuaca, risiko, new LayananJelajah(cuaca));
    }

    private static HttpClient BuatHttp()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("SiagaPanas", "1.0"));
        return http;
    }
}
