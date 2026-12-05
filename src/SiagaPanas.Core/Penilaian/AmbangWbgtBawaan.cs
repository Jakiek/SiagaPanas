using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Penilaian;

/// <summary>
/// Tabel ambang WBGT cadangan, dipakai jika database tidak tersedia.
/// HARUS sama persis dengan 10 baris <c>ambang_wbgt</c> di <c>database/seed.sql</c>: ACSM Expert Consensus Statement on
/// Exertional Heat Illness 2023 (Roberts dkk., Curr Sports Med Rep 22(4):134-149), Tabel 7, Kategori wilayah 3
/// (docs/riset/wbgt-acsm-2023.md). Batas disimpan sebagaimana tercetak (resolusi 0,1 °C, MinC dan MaxC inklusif);
/// pemetaan pita ke level 0..4 adalah keputusan desain. terlatih = kolom "teraklimatisasi, bugar, risiko rendah";
/// belum_terlatih = "belum teraklimatisasi, tidak bugar, risiko tinggi". Ubah seed dan tabel ini bersamaan.
/// </summary>
public static class AmbangWbgtBawaan
{
    public static IReadOnlyList<AmbangWbgt> Tabel { get; } =
    [
        new(ProfilPeserta.BelumTerlatih, LevelRisiko.Aman, 0.0, 18.3, "Normal"),
        new(ProfilPeserta.BelumTerlatih, LevelRisiko.Waspada, 18.4, 25.6, "Tambah istirahat, pantau cairan, kurangi durasi total"),
        new(ProfilPeserta.BelumTerlatih, LevelRisiko.SangatWaspada, 25.7, 27.8, "Tambah istirahat, kurangi intensitas dan durasi"),
        new(ProfilPeserta.BelumTerlatih, LevelRisiko.Bahaya, 27.9, 30.0, "Istirahat:kerja 1:1, batasi latihan intens"),
        new(ProfilPeserta.BelumTerlatih, LevelRisiko.BahayaEkstrem, 30.1, null, "Batalkan atau hentikan latihan/kompetisi"),
        new(ProfilPeserta.Terlatih, LevelRisiko.Aman, 0.0, 25.6, "Normal; pantau cairan, batasi perlengkapan pelindung"),
        new(ProfilPeserta.Terlatih, LevelRisiko.Waspada, 25.7, 27.8, "Normal; tambah istirahat (min. 3x/jam @4 menit)"),
        new(ProfilPeserta.Terlatih, LevelRisiko.SangatWaspada, 27.9, 30.0, "Tambah istirahat (min. 4x @4 menit), durasi <2 jam"),
        new(ProfilPeserta.Terlatih, LevelRisiko.Bahaya, 30.1, 32.2, "Maks. 1 jam, tanpa latihan kondisi, istirahat 20 menit"),
        new(ProfilPeserta.Terlatih, LevelRisiko.BahayaEkstrem, 32.3, null, "Batalkan"),
    ];
}
