using System.Text.RegularExpressions;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Halaman;

/// <summary>Butir ComboBox bertipe: tampil sebagai teks, membawa nilai.</summary>
internal sealed class PilihanCombo<T>(T nilai, string teks)
{
    public T Nilai { get; } = nilai;
    public override string ToString() => teks;
}

/// <summary>Pembantu kecil bersama untuk form Lokasi Saya dan Jadwal Kegiatan (nama tampilan enum, ComboBox, pesan galat).</summary>
internal static partial class PembantuFormHalaman
{
    [GeneratedRegex(@"\s*\(Parameter '[^']*'\)\s*$")]
    private static partial Regex PolaParameter();

    /// <summary>Pesan ArgumentException/ArgumentOutOfRangeException tanpa ekor "(Parameter 'x')" dan baris "Actual value".</summary>
    public static string Pesan(Exception ex)
    {
        string pesan = ex.Message;
        int baris = pesan.IndexOf('\n');
        if (baris >= 0) pesan = pesan[..baris];
        pesan = PolaParameter().Replace(pesan, "").Trim();
        return pesan.Length == 0 ? "Data yang diisi tidak valid." : pesan;
    }

    /// <summary>"dd MMM HH:mm–HH:mm" (tanggal selesai ikut ditulis jika berbeda); <paramref name="denganHari"/> memakai nama hari dan tahun.</summary>
    public static string Rentang(DateTime mulai, DateTime selesai, bool denganHari = false)
    {
        string awal = mulai.ToString(denganHari ? "dddd, dd MMM yyyy HH:mm" : "dd MMM HH:mm", Tema.Budaya);
        string akhir = selesai.Date == mulai.Date ? selesai.ToString("HH:mm", Tema.Budaya) : selesai.ToString("dd MMM HH:mm", Tema.Budaya);
        return $"{awal}–{akhir}";
    }

    public static string Potong(string teks, int maks) => teks.Length <= maks ? teks : teks[..maks];

    // ---------------------------------------------------------------- nama tampilan

    public static string NamaKategoriRentan(KategoriRentan k) => k switch
    {
        KategoriRentan.Anak => "Anak-anak",
        KategoriRentan.Lansia => "Lansia",
        KategoriRentan.IbuHamil => "Ibu hamil",
        KategoriRentan.PenyakitKronis => "Penyakit kronis",
        KategoriRentan.PekerjaLapangan => "Pekerja lapangan",
        _ => k.ToString(),
    };

    public static string NamaIntensitas(Intensitas i) => i switch
    {
        Intensitas.Ringan => "Ringan",
        Intensitas.Sedang => "Sedang",
        Intensitas.Berat => "Berat",
        _ => i.ToString(),
    };

    public static string NamaJenisOlahraga(JenisOlahraga j) => j switch
    {
        JenisOlahraga.Lari => "Lari",
        JenisOlahraga.SepakBola => "Sepak bola/futsal",
        JenisOlahraga.Bersepeda => "Bersepeda",
        JenisOlahraga.Hiking => "Hiking",
        JenisOlahraga.Lainnya => "Lainnya",
        _ => j.ToString(),
    };

    public static string NamaProfil(ProfilPeserta p) => p switch
    {
        ProfilPeserta.Terlatih => "Terlatih",
        ProfilPeserta.BelumTerlatih => "Belum terlatih",
        _ => p.ToString(),
    };

    public static string NamaStatus(StatusKegiatan s) => s switch
    {
        StatusKegiatan.Terjadwal => "Terjadwal",
        StatusKegiatan.Dipindah => "Dipindah",
        StatusKegiatan.Dibatalkan => "Dibatalkan",
        StatusKegiatan.Selesai => "Selesai",
        _ => s.ToString(),
    };

    public static string NamaMetode(JenisMetode m) => m switch
    {
        JenisMetode.Wbgt => "WBGT",
        _ => "Heat index",
    };

    // ---------------------------------------------------------------- pembuat kontrol

    public static ComboBox BuatCombo() => new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Font = Tema.Dasar,
        Anchor = AnchorStyles.Left | AnchorStyles.Right,
        Margin = new Padding(3, 4, 3, 4),
        IntegralHeight = false,
    };

    public static NumericUpDown BuatAngka(decimal min, decimal maks, int desimal, decimal kenaikan) => new()
    {
        Minimum = min,
        Maximum = maks,
        DecimalPlaces = desimal,
        Increment = kenaikan,
        Font = Tema.Dasar,
        Anchor = AnchorStyles.Left | AnchorStyles.Right,
        Margin = new Padding(3, 4, 3, 4),
        TextAlign = HorizontalAlignment.Right,
    };

    public static void IsiCombo<T>(ComboBox combo, IEnumerable<(T Nilai, string Teks)> butir)
    {
        combo.Items.Clear();
        foreach (var (nilai, teks) in butir) combo.Items.Add(new PilihanCombo<T>(nilai, teks));
        if (combo.Items.Count > 0) combo.SelectedIndex = 0;
    }

    public static void Pilih<T>(ComboBox combo, T nilai)
    {
        for (int i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is not PilihanCombo<T> p || !EqualityComparer<T>.Default.Equals(p.Nilai, nilai)) continue;
            combo.SelectedIndex = i;
            return;
        }
    }

    public static T Ambil<T>(ComboBox combo, T bawaan) => combo.SelectedItem is PilihanCombo<T> p ? p.Nilai : bawaan;

    /// <summary>Tata letak berpasangan: [label][kontrol] sebanyak <paramref name="perBaris"/> pasang per baris; kolom kontrol berbagi lebar.</summary>
    public static TableLayoutPanel BuatGridPasangan(IReadOnlyList<(string Label, Control Kontrol)> butir, int perBaris)
    {
        var tata = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = perBaris * 2,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
        };
        for (int c = 0; c < perBaris; c++)
        {
            tata.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tata.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / perBaris));
        }
        int jumlahBaris = (butir.Count + perBaris - 1) / perBaris;
        tata.RowCount = jumlahBaris;
        for (int r = 0; r < jumlahBaris; r++) tata.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        for (int i = 0; i < butir.Count; i++)
        {
            int baris = i / perBaris, kolom = (i % perBaris) * 2;
            var label = Tema.BuatLabel(butir[i].Label);
            label.Anchor = AnchorStyles.Left;
            label.Margin = new Padding(i % perBaris == 0 ? 3 : 12, 0, 6, 0);
            tata.Controls.Add(label, kolom, baris);
            tata.Controls.Add(butir[i].Kontrol, kolom + 1, baris);
        }
        return tata;
    }
}
