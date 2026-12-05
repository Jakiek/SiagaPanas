namespace SiagaPanas.Data;

/// <summary>
/// Galat dari lapisan data. Pesan berbahasa Indonesia dan aman ditampilkan ke pengguna;
/// <see cref="Exception.InnerException"/> menyimpan galat asli (Npgsql) untuk log.
/// </summary>
public class GalatDataException : Exception
{
    public GalatDataException(string pesan) : base(pesan) { }
    public GalatDataException(string pesan, Exception inner) : base(pesan, inner) { }
}

/// <summary>Baris yang diubah atau dihapus tidak ada (id tidak ditemukan).</summary>
public class DataTidakDitemukanException : GalatDataException
{
    public DataTidakDitemukanException(string pesan) : base(pesan) { }
}
