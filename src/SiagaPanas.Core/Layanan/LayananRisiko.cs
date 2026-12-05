using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Kalkulasi;
using SiagaPanas.Core.Kontrak;
using SiagaPanas.Core.Model;
using SiagaPanas.Core.Penilaian;

namespace SiagaPanas.Core.Layanan;

public record HasilRisiko(HasilPrakiraan Prakiraan, IReadOnlyList<PenilaianRisiko> Penilaian);

public record HasilKondisi(KondisiSaatIni Kondisi, PenilaianRisiko Penilaian)
{
    public PembacaanCuaca Pembacaan => Kondisi.Pembacaan;
}

/// <summary>
/// Titik masuk logika risiko untuk UI dan Web API: ambil cuaca, nilai risiko, simpan ke database (jika ada repositori).
/// Kegagalan menyimpan tidak menggagalkan hasil; dicatat lewat <c>pencatat</c>.
/// </summary>
public sealed class LayananRisiko(IPenyediaCuaca cuaca, PenilaiRisiko penilai, IRepositoriCuaca? repoCuaca = null,
    Action<Exception>? pencatat = null, Func<DateTime>? sekarangWib = null)
{
    private const int HariCari = 7;

    private readonly IPenyediaCuaca _cuaca = cuaca ?? throw new ArgumentNullException(nameof(cuaca));
    private readonly PenilaiRisiko _penilai = penilai ?? throw new ArgumentNullException(nameof(penilai));
    private readonly PerencanaKegiatan _perencana = new(penilai);
    private readonly Func<DateTime> _sekarang = sekarangWib ?? (() => DateTime.UtcNow.AddHours(7));

    /// <summary>Prakiraan + penilaian per jam. Jika kegiatan olahraga diberikan, penilaian memakai WBGT.</summary>
    public async Task<HasilRisiko> PrakiraanRisikoAsync(Lokasi lokasi, Kegiatan? kegiatan = null, int hari = 7, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(lokasi);
        var prakiraan = await _cuaca.PrakiraanPerJamAsync(lokasi.Koordinat, hari, ct);
        var penilaian = _penilai.NilaiSemua(prakiraan.PerJam, lokasi, kegiatan);
        await SimpanAsync(lokasi, prakiraan, ct);
        return new HasilRisiko(prakiraan, penilaian);
    }

    public async Task<HasilKondisi> KondisiSaatIniAsync(Lokasi lokasi, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(lokasi);
        var kondisi = await _cuaca.KondisiSaatIniAsync(lokasi.Koordinat, ct);
        return new HasilKondisi(kondisi, _penilai.Nilai(kondisi.Pembacaan, lokasi));
    }

    /// <summary>Jam pada <paramref name="tanggal"/> dengan level efektif ≥ <paramref name="min"/>, urut waktu.</summary>
    public static IReadOnlyList<PenilaianRisiko> JamBerbahaya(IReadOnlyList<PenilaianRisiko> penilaian, DateOnly tanggal,
        LevelRisiko min = LevelRisiko.SangatWaspada) =>
        penilaian.Where(p => DateOnly.FromDateTime(p.Waktu) == tanggal && p.LevelEfektif >= min).OrderBy(p => p.Waktu).ToList();

    public async Task<HasilCekKegiatan> CekKegiatanAsync(Kegiatan kegiatan, Lokasi lokasi, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(kegiatan);
        ArgumentNullException.ThrowIfNull(lokasi);
        var prakiraan = await _cuaca.PrakiraanPerJamAsync(lokasi.Koordinat, HariSampai(kegiatan.Selesai), ct);
        return _perencana.CekBentrok(kegiatan, lokasi, prakiraan.PerJam);
    }

    public async Task<DateTime?> SarankanJamAmanAsync(Kegiatan kegiatan, Lokasi lokasi, DateTime mulaiCari, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(kegiatan);
        ArgumentNullException.ThrowIfNull(lokasi);
        var prakiraan = await _cuaca.PrakiraanPerJamAsync(lokasi.Koordinat,
            HariSampai(mulaiCari.AddDays(HariCari).AddHours(kegiatan.DurasiJam)), ct);
        return _perencana.SarankanJamAman(kegiatan, lokasi, prakiraan.PerJam, mulaiCari);
    }

    /// <summary>Jumlah hari prakiraan (dari hari ini) agar mencakup <paramref name="akhir"/>; dibatasi 1–16 (batas Open-Meteo).</summary>
    private int HariSampai(DateTime akhir) => Math.Clamp((akhir.Date - _sekarang().Date).Days + 1, 1, 16);

    private async Task SimpanAsync(Lokasi lokasi, HasilPrakiraan prakiraan, CancellationToken ct)
    {
        if (repoCuaca is null || prakiraan.Sumber != SumberData.Langsung || lokasi.Id <= 0 || prakiraan.PerJam.Count == 0) return;
        try
        {
            await repoCuaca.UpsertAsync(lokasi.Id, prakiraan.PerJam, ct);
            // Penilaian yang disimpan selalu heat index umum (kegiatanId null), terlepas dari kegiatan yang dinilai.
            await repoCuaca.SimpanPenilaianAsync(lokasi.Id, null, _penilai.NilaiSemua(prakiraan.PerJam, lokasi, null), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            pencatat?.Invoke(ex);
        }
    }
}
