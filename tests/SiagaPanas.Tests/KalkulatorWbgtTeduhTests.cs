using SiagaPanas.Core.Kalkulasi;
using SiagaPanas.Core.Model;
using SiagaPanas.Core.Penilaian;

namespace SiagaPanas.Tests;

/// <summary>WBGT hibrida: sWBGT saat bermatahari, WBGT teduh (Stull 2011 + ISO 7243 tanpa beban surya) saat tidak (docs/riset/wbgt-teduh.md).</summary>
public class KalkulatorWbgtTeduhTests
{
    [Theory]
    [InlineData(27, 82, 24.53, 25.27)]
    [InlineData(24, 90, 22.71, 23.10)]
    [InlineData(33, 55, 25.80, 27.96)]
    public void Stull_dan_wbgt_teduh_sesuai_contoh_riset(double t, double rh, double tw, double teduh)
    {
        Assert.Equal(tw, KalkulatorWbgt.SuhuBolaBasahC(t, rh), 2);
        Assert.Equal(teduh, KalkulatorWbgt.HitungTeduhC(t, rh), 2);
    }

    [Theory]
    [InlineData(null, true)]      // radiasi tidak diketahui → anggap bermatahari (konservatif)
    [InlineData(119.9, false)]
    [InlineData(120.0, true)]     // batas sunshine WMO
    [InlineData(0.0, false)]
    public void Ambang_sinar_matahari_120_w_m2(double? dni, bool bermatahari) =>
        Assert.Equal(bermatahari, KalkulatorWbgt.AdaSinarMatahari(dni));

    [Fact]
    public void Hibrida_memilih_rumus_sesuai_radiasi()
    {
        Assert.Equal(KalkulatorWbgt.HitungC(27, 82), KalkulatorWbgt.HitungC(27, 82, 500));
        Assert.Equal(KalkulatorWbgt.HitungC(27, 82), KalkulatorWbgt.HitungC(27, 82, null));
        Assert.Equal(KalkulatorWbgt.HitungTeduhC(27, 82), KalkulatorWbgt.HitungC(27, 82, 0));
        Assert.True(KalkulatorWbgt.HitungTeduhC(27, 82) < KalkulatorWbgt.HitungC(27, 82)); // malam lembap tidak lagi ~30 °C
    }

    [Fact]
    public void Malam_lembap_tidak_lagi_batalkan_untuk_peserta_terlatih()
    {
        var metode = new MetodeWbgt(AmbangWbgtBawaan.Tabel);
        var lapangan = Lokasi.Buat(JenisLokasi.Olahraga, 1, "Lapangan", new Koordinat(-7.8, 110.4), null);
        var mulai = new DateTime(2031, 5, 10, 5, 0, 0);
        var lari = new Kegiatan(0, 1, "Lari pagi", mulai, mulai.AddHours(1), Intensitas.Berat, true,
            JenisOlahraga.Lari, ProfilPeserta.Terlatih, 20, StatusKegiatan.Terjadwal);

        var malam = metode.Nilai(new PembacaanCuaca(mulai, 27, 82, RadiasiLangsung: 0), lapangan, lari);
        var siang = metode.Nilai(new PembacaanCuaca(mulai, 27, 82, RadiasiLangsung: 600), lapangan, lari);

        Assert.Equal(LevelRisiko.Aman, malam.LevelDasar);          // 25,3 °C → ≤ 25,6 terlatih
        Assert.True(siang.LevelDasar >= LevelRisiko.Bahaya);        // sWBGT ≈ 30,7 °C
    }

    [Fact]
    public void Radiasi_negatif_ditolak() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new PembacaanCuaca(new DateTime(2031, 5, 10), 27, 82, RadiasiLangsung: -1));
}
