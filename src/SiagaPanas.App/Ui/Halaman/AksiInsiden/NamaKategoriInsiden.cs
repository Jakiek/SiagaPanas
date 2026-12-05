using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Halaman.AksiInsiden;

/// <summary>Nama tampilan Indonesia untuk <see cref="KategoriInsiden"/> (dipakai tab Insiden dan Laporan).</summary>
public static class NamaKategoriInsiden
{
    public static string Nama(KategoriInsiden kategori) => kategori switch
    {
        KategoriInsiden.Pingsan => "Pingsan",
        KategoriInsiden.Dehidrasi => "Dehidrasi",
        KategoriInsiden.KramPanas => "Kram panas",
        KategoriInsiden.KelelahanPanas => "Kelelahan panas",
        KategoriInsiden.HeatStroke => "Heat stroke (sengatan panas)",
        KategoriInsiden.Lainnya => "Lainnya",
        _ => kategori.ToString(),
    };

    /// <summary>ArgumentException menambahkan " (Parameter 'x')" ke pesan; dibuang agar aman tampil di UI.</summary>
    public static string PesanBersih(Exception ex) => ex.Message.Split(" (Parameter", 2)[0];
}
