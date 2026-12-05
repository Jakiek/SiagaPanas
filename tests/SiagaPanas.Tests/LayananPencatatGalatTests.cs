using SiagaPanas.Core.Layanan;

namespace SiagaPanas.Tests;

[Collection("PencatatGalat")]
public class LayananPencatatGalatTests
{
    [Fact]
    public void Catat_MenambahBarisBerstempelDanTidakMelempar()
    {
        string folder = Path.Combine(Path.GetTempPath(), "siagapanas-log-" + Guid.NewGuid().ToString("N"));
        string asli = PencatatGalat.JalurBerkas;
        try
        {
            PencatatGalat.JalurBerkas = Path.Combine(folder, "data", "galat.log");
            PencatatGalat.Catat("halo");
            PencatatGalat.Catat(new InvalidOperationException("rusak\nbaris dua"));
            Parallel.For(0, 20, i => PencatatGalat.Catat($"paralel {i}"));

            var baris = File.ReadAllLines(PencatatGalat.JalurBerkas);
            Assert.Equal(22, baris.Length);
            Assert.Matches(@"^\d{4}-\d\d-\d\d \d\d:\d\d:\d\d halo$", baris[0]);
            Assert.Contains("InvalidOperationException", baris[1]);

            PencatatGalat.JalurBerkas = Path.Combine(folder, "data", "galat.log", "tidak-bisa"); // jalur mustahil: berkas, bukan folder
            PencatatGalat.Catat("tidak boleh melempar");
        }
        finally
        {
            PencatatGalat.JalurBerkas = asli;
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }
}
