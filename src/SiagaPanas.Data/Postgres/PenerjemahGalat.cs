using System.Net.Sockets;
using Npgsql;

namespace SiagaPanas.Data.Postgres;

/// <summary>Mengubah galat Npgsql menjadi <see cref="GalatDataException"/> berpesan Indonesia.</summary>
internal static class PenerjemahGalat
{
    public const string PesanTidakTerhubung =
        "Tidak dapat terhubung ke database. Pastikan PostgreSQL berjalan dan connection string benar.";

    /// <summary>Null jika galat bukan urusan lapisan data (mis. pembatalan atau bug program) dan harus lewat apa adanya.</summary>
    public static GalatDataException? Terjemahkan(Exception e)
    {
        switch (e)
        {
            case GalatDataException g:
                return g;
            case PostgresException pg:
                return DariPostgres(pg);
            case NpgsqlException n:
                return new GalatDataException(PesanTidakTerhubung + " (" + Ringkas(n) + ")", n);
            case SocketException s:
                return new GalatDataException(PesanTidakTerhubung + " (" + s.Message + ")", s);
            case TimeoutException t:
                return new GalatDataException("Waktu tunggu database habis. Coba lagi sebentar lagi.", t);
            case System.IO.IOException io:
                return new GalatDataException(PesanTidakTerhubung + " (koneksi terputus)", io);
            default:
                return null;
        }
    }

    private static string Ringkas(NpgsqlException e) => (e.InnerException ?? e).Message;

    private static GalatDataException DariPostgres(PostgresException pg)
    {
        string kendala = pg.ConstraintName ?? "";
        switch (pg.SqlState)
        {
            case PostgresErrorCodes.UniqueViolation:
                return new GalatDataException(PesanUnik(kendala), pg);
            case PostgresErrorCodes.CheckViolation:
                return new GalatDataException($"Data melanggar aturan: {PesanCek(kendala)}.", pg);
            case PostgresErrorCodes.NotNullViolation:
                return new GalatDataException($"Data wajib diisi: kolom {pg.ColumnName ?? "?"}.", pg);
            case PostgresErrorCodes.ForeignKeyViolation:
                // Tanpa nama constraint = dilempar fungsi kita sendiri (pesannya sudah Indonesia).
                return new GalatDataException(
                    kendala.Length == 0
                        ? pg.MessageText
                        : $"Data masih dipakai atau terkait data lain, atau data induknya tidak ada ({kendala}).", pg);
            case PostgresErrorCodes.InvalidParameterValue:
                return new GalatDataException($"Data tidak valid: {pg.MessageText}", pg);
            case PostgresErrorCodes.InvalidPassword:
            case PostgresErrorCodes.InvalidAuthorizationSpecification:
                return new GalatDataException("Tidak dapat terhubung ke database: username atau password PostgreSQL salah.", pg);
            case PostgresErrorCodes.InvalidCatalogName:
                return new GalatDataException("Tidak dapat terhubung ke database: database belum dibuat.", pg);
            case PostgresErrorCodes.UndefinedFunction:
            case PostgresErrorCodes.UndefinedTable:
                return new GalatDataException("Skema database SiagaPanas belum lengkap. Jalankan Siapkan-Database.", pg);
            default:
                return new GalatDataException($"Galat database ({pg.SqlState}): {pg.MessageText}", pg);
        }
    }

    private static string PesanUnik(string kendala) => kendala switch
    {
        "pengguna_username_key" => "Username sudah dipakai.",
        "kelompok_rentan_lokasi_id_kategori_key" => "Kategori kelompok rentan tercatat ganda.",
        "pembacaan_cuaca_lokasi_id_waktu_key" => "Pembacaan cuaca untuk jam itu sudah ada.",
        "kota_referensi_nama_key" => "Nama kota sudah ada.",
        _ => "Data yang sama sudah ada (duplikat).",
    };

    private static string PesanCek(string kendala) => kendala switch
    {
        "ck_kegiatan_waktu" => "waktu selesai harus setelah waktu mulai",
        "ck_kegiatan_olahraga_lengkap" => "jenis olahraga dan profil peserta harus diisi bersama",
        "" => "batas nilai kolom terlampaui",
        _ => kendala,
    };
}
