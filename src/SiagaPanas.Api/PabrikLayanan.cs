using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Layanan;
using SiagaPanas.Core.Penilaian;

namespace SiagaPanas.Api;

/// <summary>
/// Menyediakan <see cref="LayananRisiko"/> (tanpa repositori cuaca: API read-only) dan <see cref="LayananJelajah"/>.
/// Tabel ambang WBGT dimuat dari database sekali (malas); jika database tidak ada atau galat, dipakai
/// <see cref="PenilaiRisiko.Bawaan"/> dan percobaan berikutnya baru dilakukan setelah <see cref="JedaUlang"/>.
/// </summary>
public sealed class PabrikLayanan(IPenyediaCuaca cuaca, ISumberReferensi referensi)
{
    private static readonly TimeSpan JedaUlang = TimeSpan.FromMinutes(1);

    private readonly SemaphoreSlim _kunci = new(1, 1);
    private LayananRisiko? _risiko;
    private DateTime _ulangSetelahUtc;

    public LayananJelajah Jelajah { get; } = new(cuaca);

    public async Task<LayananRisiko> RisikoAsync(CancellationToken ct)
    {
        if (_risiko is not null && DateTime.UtcNow < _ulangSetelahUtc) return _risiko;
        await _kunci.WaitAsync(ct);
        try
        {
            if (_risiko is not null && DateTime.UtcNow < _ulangSetelahUtc) return _risiko;
            PenilaiRisiko penilai;
            bool dariDb = false;
            try
            {
                penilai = PenilaiRisiko.Dengan(await referensi.AmbangWbgtAsync(ct));
                dariDb = true;
            }
            catch (Exception ex) when (ex is ReferensiTidakTersediaException or ArgumentException)
            {
                if (ex is ArgumentException) PencatatGalat.Catat("Ambang WBGT dari database tidak valid, memakai bawaan", ex);
                penilai = PenilaiRisiko.Bawaan();
            }
            _risiko = new LayananRisiko(cuaca, penilai);
            // Dari database: dimuat sekali. Cadangan bawaan: coba lagi ke database setelah jeda.
            _ulangSetelahUtc = dariDb ? DateTime.MaxValue : DateTime.UtcNow + JedaUlang;
            return _risiko;
        }
        finally { _kunci.Release(); }
    }
}
