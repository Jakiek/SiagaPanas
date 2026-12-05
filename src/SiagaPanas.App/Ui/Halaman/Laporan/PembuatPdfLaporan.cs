using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Color = QuestPDF.Infrastructure.Color;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Halaman.Laporan;

/// <summary>Satu baris tabel insiden di PDF (semua sudah berupa teks siap cetak).</summary>
public sealed record BarisInsidenPdf(DateTime Waktu, string Lokasi, string Kategori, int JumlahOrang, string Tindakan, string DicatatOleh);

/// <summary>
/// Data laporan bulanan untuk PDF. Sengaja tanpa tipe UI (WinForms/System.Drawing) supaya
/// <see cref="PembuatPdfLaporan"/> bisa dipanggil dan diuji tanpa antarmuka.
/// </summary>
public sealed record DataLaporanPdf(
    string NamaLokasi,
    int Tahun,
    int Bulan,
    IReadOnlyDictionary<LevelRisiko, int> HariPerLevel,
    int JumlahInsiden,
    int OrangTerdampak,
    int KegiatanDipindah,
    int KegiatanDibatalkan,
    IReadOnlyList<BarisInsidenPdf> Insiden,
    DateTime DicetakPada,
    string DicetakOleh);

/// <summary>Membuat PDF laporan bulanan (A4) dengan QuestPDF. Aman dipanggil dari thread latar (<c>Task.Run</c>).</summary>
public static class PembuatPdfLaporan
{
    private static readonly CultureInfo Budaya = new("id-ID");

    // Warna level sama dengan Tema.WarnaLevel (docs/desain-ui.md); diulang di sini agar kelas ini bebas dari System.Drawing.
    private static readonly string[] WarnaLevelHex = ["#2E7D32", "#F9A825", "#EF6C00", "#C62828", "#6A1B9A"];
    private static readonly string[] NamaLevel = ["Aman", "Waspada", "Sangat Waspada", "Bahaya", "Bahaya Ekstrem"];

    private static readonly Color WarnaUtama = Color.FromHex("#111827");
    private static readonly Color WarnaSekunder = Color.FromHex("#6B7280");
    private static readonly Color WarnaGaris = Color.FromHex("#E0E3E7");
    private static readonly Color WarnaAksen = Color.FromHex("#EA580C");
    private static readonly Color WarnaLatarKepala = Color.FromHex("#F5F6F8");

    static PembuatPdfLaporan()
    {
        // Lisensi Community (docs/riset/lisensi-dan-batas.md): wajib diatur sekali sebelum membuat dokumen.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    /// <summary>Nama bulan Indonesia (1-12), mis. "Desember".</summary>
    public static string NamaBulan(int bulan) => Budaya.DateTimeFormat.GetMonthName(Math.Clamp(bulan, 1, 12));

    /// <summary>Nama berkas yang disarankan: <c>Laporan-SiagaPanas-&lt;lokasi&gt;-&lt;yyyy-MM&gt;.pdf</c> (karakter terlarang diganti).</summary>
    public static string NamaBerkasSaran(string namaLokasi, int tahun, int bulan)
    {
        var terlarang = Path.GetInvalidFileNameChars().Concat("\\/:*?\"<>|").ToArray(); // set Windows juga, walau dijalankan di OS lain
        string aman = new((namaLokasi ?? "").Select(c => terlarang.Contains(c) || char.IsWhiteSpace(c) ? '-' : c).ToArray());
        aman = string.Join('-', aman.Split('-', StringSplitOptions.RemoveEmptyEntries));
        if (aman.Length == 0) aman = "Lokasi";
        if (aman.Length > 60) aman = aman[..60];
        return $"Laporan-SiagaPanas-{aman}-{tahun:0000}-{bulan:00}.pdf";
    }

    /// <summary>Membuat PDF dan mengembalikan byte-nya.</summary>
    public static byte[] Buat(DataLaporanPdf data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return Dokumen(data).GeneratePdf();
    }

    /// <summary>Membuat PDF langsung ke berkas.</summary>
    public static void Simpan(DataLaporanPdf data, string jalur)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentException.ThrowIfNullOrWhiteSpace(jalur);
        Dokumen(data).GeneratePdf(jalur);
    }

    private static Document Dokumen(DataLaporanPdf d)
    {
        string periode = $"{NamaBulan(d.Bulan)} {d.Tahun}";
        return Document.Create(dokumen =>
        {
            dokumen.Page(halaman =>
            {
                halaman.Size(PageSizes.A4);
                halaman.Margin(36);
                halaman.DefaultTextStyle(g => g.FontSize(10).FontColor(WarnaUtama));

                halaman.Header().Element(k => Kepala(k, d, periode));
                halaman.Content().PaddingVertical(12).Column(kolom =>
                {
                    kolom.Spacing(14);
                    kolom.Item().Element(k => Ringkasan(k, d));
                    kolom.Item().Element(k => Kpi(k, d));
                    kolom.Item().Element(k => TabelInsiden(k, d));
                    kolom.Item().Element(Metodologi);
                });
                halaman.Footer().AlignCenter().Text(t =>
                {
                    t.DefaultTextStyle(g => g.FontSize(8).FontColor(WarnaSekunder));
                    t.Span($"Dicetak {d.DicetakPada.ToString("dd MMMM yyyy HH:mm", Budaya)} WIB oleh {d.DicetakOleh} · halaman ");
                    t.CurrentPageNumber();
                    t.Span("/");
                    t.TotalPages();
                });
            });
        });
    }

    private static void Kepala(IContainer k, DataLaporanPdf d, string periode)
    {
        k.BorderBottom(2).BorderColor(WarnaAksen).PaddingBottom(8).Row(baris =>
        {
            baris.RelativeItem().Column(kolom =>
            {
                kolom.Item().Text("SiagaPanas").FontSize(20).Bold().FontColor(WarnaAksen);
                kolom.Item().Text("Laporan Risiko Panas Bulanan").FontSize(11).FontColor(WarnaSekunder);
            });
            baris.RelativeItem().AlignRight().Column(kolom =>
            {
                kolom.Item().AlignRight().Text(d.NamaLokasi).Bold().FontSize(12);
                kolom.Item().AlignRight().Text($"Periode: {periode}").FontColor(WarnaSekunder);
            });
        });
    }

    private static void Ringkasan(IContainer k, DataLaporanPdf d)
    {
        k.Column(kolom =>
        {
            kolom.Spacing(6);
            kolom.Item().Text("Hari per level risiko").Bold().FontSize(12);
            kolom.Item().Table(tabel =>
            {
                tabel.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(3);
                    c.RelativeColumn(1);
                });
                tabel.Header(h =>
                {
                    h.Cell().Element(SelKepala).Text("Level");
                    h.Cell().Element(SelKepala).AlignRight().Text("Jumlah hari");
                });
                int total = 0;
                foreach (var level in Enum.GetValues<LevelRisiko>())
                {
                    int hari = d.HariPerLevel.TryGetValue(level, out int n) ? n : 0;
                    total += hari;
                    var latar = Color.FromHex(WarnaLevelHex[(int)level]);
                    tabel.Cell().Background(latar).Padding(4)
                        .Text($"{(int)level} - {NamaLevel[(int)level]}").Bold().FontColor(TeksKontras((int)level));
                    tabel.Cell().Element(SelIsi).AlignRight().Text(hari.ToString(Budaya));
                }
                tabel.Cell().Element(SelIsi).Text("Total hari terdata").Bold();
                tabel.Cell().Element(SelIsi).AlignRight().Text(total.ToString(Budaya)).Bold();
            });
            kolom.Item().Text("Level sebuah hari = level efektif tertinggi pada hari itu. Hari tanpa data penilaian tidak dihitung.")
                .FontSize(8).FontColor(WarnaSekunder);
        });
    }

    private static void Kpi(IContainer k, DataLaporanPdf d)
    {
        k.Row(baris =>
        {
            baris.Spacing(8);
            Kotak(baris.RelativeItem(), "Jumlah insiden", d.JumlahInsiden);
            Kotak(baris.RelativeItem(), "Orang terdampak", d.OrangTerdampak);
            Kotak(baris.RelativeItem(), "Kegiatan dipindah", d.KegiatanDipindah);
            Kotak(baris.RelativeItem(), "Kegiatan dibatalkan", d.KegiatanDibatalkan);
        });

        static void Kotak(IContainer sel, string judul, int nilai)
        {
            sel.Border(1).BorderColor(WarnaGaris).Padding(8).Column(kolom =>
            {
                kolom.Item().Text(judul).FontSize(9).FontColor(WarnaSekunder);
                kolom.Item().Text(nilai.ToString(Budaya)).FontSize(20).Bold();
            });
        }
    }

    private static void TabelInsiden(IContainer k, DataLaporanPdf d)
    {
        k.Column(kolom =>
        {
            kolom.Spacing(6);
            kolom.Item().Text("Insiden pada periode ini").Bold().FontSize(12);
            if (d.Insiden.Count == 0)
            {
                kolom.Item().Text("Tidak ada insiden yang tercatat pada periode ini.").FontColor(WarnaSekunder);
                return;
            }
            kolom.Item().Table(tabel =>
            {
                tabel.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(88);
                    c.RelativeColumn(2);
                    c.RelativeColumn(2);
                    c.ConstantColumn(40);
                    c.RelativeColumn(3);
                    c.RelativeColumn(2);
                });
                tabel.Header(h =>
                {
                    h.Cell().Element(SelKepala).Text("Waktu");
                    h.Cell().Element(SelKepala).Text("Lokasi");
                    h.Cell().Element(SelKepala).Text("Kategori");
                    h.Cell().Element(SelKepala).AlignRight().Text("Orang");
                    h.Cell().Element(SelKepala).Text("Tindakan");
                    h.Cell().Element(SelKepala).Text("Dicatat oleh");
                });
                foreach (var b in d.Insiden)
                {
                    tabel.Cell().Element(SelIsi).Text(b.Waktu.ToString("dd MMM yyyy HH:mm", Budaya));
                    tabel.Cell().Element(SelIsi).Text(b.Lokasi);
                    tabel.Cell().Element(SelIsi).Text(b.Kategori);
                    tabel.Cell().Element(SelIsi).AlignRight().Text(b.JumlahOrang.ToString(Budaya));
                    tabel.Cell().Element(SelIsi).Text(string.IsNullOrWhiteSpace(b.Tindakan) ? "-" : b.Tindakan);
                    tabel.Cell().Element(SelIsi).Text(b.DicatatOleh);
                }
            });
        });
    }

    private static void Metodologi(IContainer k)
    {
        k.Background(WarnaLatarKepala).Padding(10).Column(kolom =>
        {
            kolom.Spacing(3);
            kolom.Item().Text("Catatan metodologi").Bold().FontSize(10);
            kolom.Item().Text(t =>
            {
                t.DefaultTextStyle(g => g.FontSize(8).FontColor(WarnaSekunder));
                t.Line("Heat index dihitung dengan rumus NOAA/NWS (Steadman dan regresi Rothfusz) dari suhu dan kelembapan per jam, lalu dikelompokkan menurut kategori NOAA. Level efektif dapat naik satu tingkat untuk lokasi yang memiliki kelompok rentan.");
                t.Line("Untuk kegiatan olahraga dipakai WBGT (pendekatan sWBGT Biro Meteorologi Australia) dengan ambang ACSM 2023 sesuai profil peserta.");
                t.Line("Data cuaca: Open-Meteo (open-meteo.com), lisensi CC BY 4.0.");
                t.Span("Laporan ini bukan pengganti peringatan resmi BMKG atau pengukuran WBGT dengan alat.");
            });
        });
    }

    private static IContainer SelKepala(IContainer sel) =>
        sel.Background(WarnaLatarKepala).BorderBottom(1).BorderColor(WarnaGaris).Padding(4).DefaultTextStyle(g => g.Bold().FontSize(9));

    private static IContainer SelIsi(IContainer sel) =>
        sel.BorderBottom(0.5f).BorderColor(WarnaGaris).Padding(4).DefaultTextStyle(g => g.FontSize(9));

    private static Color TeksKontras(int level)
    {
        var latar = Color.FromHex(WarnaLevelHex[level]);
        double luminans = (0.299 * latar.Red + 0.587 * latar.Green + 0.114 * latar.Blue) / 255.0;
        return luminans > 0.6 ? WarnaUtama : Colors.White;
    }
}
