using SiagaPanas.App.Ui.Halaman;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui;

/// <summary>Satu-satunya tempat pemetaan <see cref="HalamanId"/> ke kelas halaman.</summary>
public static class PabrikHalaman
{
    public static HalamanBasis Buat(HalamanId id, KonteksAplikasi konteks) => id switch
    {
        HalamanId.Dashboard => new DashboardHalaman(konteks),
        HalamanId.LokasiSaya => new LokasiSayaHalaman(konteks),
        HalamanId.JadwalKegiatan => new JadwalKegiatanHalaman(konteks),
        HalamanId.AksiInsiden => new AksiInsidenHalaman(konteks),
        HalamanId.JelajahKota => new JelajahKotaHalaman(konteks),
        HalamanId.Laporan => new LaporanHalaman(konteks),
        HalamanId.Tentang => new TentangHalaman(konteks),
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Halaman tidak dikenal."),
    };
}
