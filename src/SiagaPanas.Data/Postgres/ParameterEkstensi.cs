using Npgsql;
using NpgsqlTypes;

namespace SiagaPanas.Data.Postgres;

/// <summary>Pembantu parameter bertipe eksplisit (tanpa tebakan tipe) dan pembaca kolom berdasarkan nama.</summary>
internal static class ParameterEkstensi
{
    private static NpgsqlParameterCollection Tambah(NpgsqlParameterCollection p, string nama, NpgsqlDbType tipe, object? nilai)
    {
        p.Add(new NpgsqlParameter(nama, tipe) { Value = nilai ?? DBNull.Value });
        return p;
    }

    public static NpgsqlParameterCollection Int(this NpgsqlParameterCollection p, string nama, int? nilai) =>
        Tambah(p, nama, NpgsqlDbType.Integer, nilai);

    public static NpgsqlParameterCollection Smallint(this NpgsqlParameterCollection p, string nama, short? nilai) =>
        Tambah(p, nama, NpgsqlDbType.Smallint, nilai);

    public static NpgsqlParameterCollection Teks(this NpgsqlParameterCollection p, string nama, string? nilai) =>
        Tambah(p, nama, NpgsqlDbType.Text, nilai);

    public static NpgsqlParameterCollection Dbl(this NpgsqlParameterCollection p, string nama, double? nilai) =>
        Tambah(p, nama, NpgsqlDbType.Double, nilai);

    public static NpgsqlParameterCollection Bool(this NpgsqlParameterCollection p, string nama, bool? nilai) =>
        Tambah(p, nama, NpgsqlDbType.Boolean, nilai);

    public static NpgsqlParameterCollection Waktu(this NpgsqlParameterCollection p, string nama, DateTime? nilai) =>
        Tambah(p, nama, NpgsqlDbType.Timestamp, nilai is null ? null : Wib(nilai.Value));

    public static NpgsqlParameterCollection Tanggal(this NpgsqlParameterCollection p, string nama, DateOnly? nilai) =>
        Tambah(p, nama, NpgsqlDbType.Date, nilai);

    public static NpgsqlParameterCollection ArrTeks(this NpgsqlParameterCollection p, string nama, string[] nilai) =>
        Tambah(p, nama, NpgsqlDbType.Array | NpgsqlDbType.Text, nilai);

    public static NpgsqlParameterCollection ArrInt(this NpgsqlParameterCollection p, string nama, int[] nilai) =>
        Tambah(p, nama, NpgsqlDbType.Array | NpgsqlDbType.Integer, nilai);

    public static NpgsqlParameterCollection ArrSmallint(this NpgsqlParameterCollection p, string nama, short[] nilai) =>
        Tambah(p, nama, NpgsqlDbType.Array | NpgsqlDbType.Smallint, nilai);

    public static NpgsqlParameterCollection ArrDbl(this NpgsqlParameterCollection p, string nama, double?[] nilai) =>
        Tambah(p, nama, NpgsqlDbType.Array | NpgsqlDbType.Double, nilai);

    public static NpgsqlParameterCollection ArrWaktu(this NpgsqlParameterCollection p, string nama, DateTime[] nilai) =>
        Tambah(p, nama, NpgsqlDbType.Array | NpgsqlDbType.Timestamp, nilai.Select(Wib).ToArray());

    /// <summary>Kolom timestamp berisi waktu WIB tanpa zona: Kind selalu Unspecified; UTC ditolak (bukan WIB).</summary>
    public static DateTime Wib(DateTime t) => t.Kind == DateTimeKind.Utc
        ? throw new ArgumentException("Waktu UTC ditolak; gunakan waktu lokal WIB (Kind Unspecified).", nameof(t))
        : DateTime.SpecifyKind(t, DateTimeKind.Unspecified);

    // ---- pembaca kolom ----
    private static int Kol(NpgsqlDataReader r, string nama) => r.GetOrdinal(nama);

    public static int Int(this NpgsqlDataReader r, string nama) => r.GetInt32(Kol(r, nama));
    public static int? IntN(this NpgsqlDataReader r, string nama) => r.IsDBNull(Kol(r, nama)) ? null : r.GetInt32(Kol(r, nama));
    public static short Smallint(this NpgsqlDataReader r, string nama) => r.GetInt16(Kol(r, nama));
    public static string Teks(this NpgsqlDataReader r, string nama) => r.GetString(Kol(r, nama));
    public static string? TeksN(this NpgsqlDataReader r, string nama) => r.IsDBNull(Kol(r, nama)) ? null : r.GetString(Kol(r, nama));
    public static double Dbl(this NpgsqlDataReader r, string nama) => r.GetDouble(Kol(r, nama));
    public static double? DblN(this NpgsqlDataReader r, string nama) => r.IsDBNull(Kol(r, nama)) ? null : r.GetDouble(Kol(r, nama));
    public static bool Bool(this NpgsqlDataReader r, string nama) => r.GetBoolean(Kol(r, nama));

    public static DateTime Waktu(this NpgsqlDataReader r, string nama) =>
        DateTime.SpecifyKind(r.GetDateTime(Kol(r, nama)), DateTimeKind.Unspecified);

    public static DateTime? WaktuN(this NpgsqlDataReader r, string nama) =>
        r.IsDBNull(Kol(r, nama)) ? null : r.Waktu(nama);
}
