using System.Net.Sockets;
using Npgsql;
using SiagaPanas.Core.Layanan;

namespace SiagaPanas.Data.Postgres;

/// <summary>
/// Mengubah galat Npgsql menjadi <see cref="GalatDataException"/> berpesan Indonesia. Pesan tidak pernah memuat nama
/// constraint/kolom mentah atau teks server berbahasa Inggris; galat asli selalu tersimpan di InnerException untuk log.
/// </summary>
internal static class PenerjemahGalat
{
    public const string PesanTidakTerhubung =
        "Tidak dapat terhubung ke database. Pastikan PostgreSQL berjalan dan connection string benar.";

    public const string PesanTimeout = "Database tidak menjawab tepat waktu. Coba lagi sebentar lagi.";

    public const string PesanDataTidakValid = "Data tidak valid menurut aturan database.";

    /// <summary>Null jika galat bukan urusan lapisan data (mis. pembatalan atau bug program) dan harus lewat apa adanya.</summary>
    public static GalatDataException? Terjemahkan(Exception e)
    {
        switch (e)
        {
            case GalatDataException g:
                return g;
            case PostgresException pg: // sebelum NpgsqlException: PostgresException adalah turunannya
                return DariPostgres(pg);
            case NpgsqlException { InnerException: TimeoutException } n: // sebelum cabang NpgsqlException umum
                return new GalatDataException(PesanTimeout, n);
            case NpgsqlException n:
                return new GalatDataException(PesanTidakTerhubung + " (" + Ringkas(n) + ")", n);
            case SocketException s:
                return new GalatDataException(PesanTidakTerhubung + " (" + s.Message + ")", s);
            case TimeoutException t:
                return new GalatDataException(PesanTimeout, t);
            case System.IO.IOException io:
                return new GalatDataException(PesanTidakTerhubung + " (koneksi terputus)", io);
            default:
                return null;
        }
    }

    private static string Ringkas(NpgsqlException e) => (e.InnerException ?? e).Message;

    /// <summary>
    /// True jika pesan server berasal dari RAISE EXCEPTION di fungsi SQL kita sendiri (berbahasa Indonesia),
    /// bukan dari mesin PostgreSQL (berbahasa Inggris).
    /// </summary>
    private static bool DariFungsiKita(PostgresException pg) => pg.Routine == "exec_stmt_raise";

    private static GalatDataException DariPostgres(PostgresException pg)
    {
        string kode = pg.SqlState;
        string kendala = pg.ConstraintName ?? "";

        // Kelas 08 (koneksi), 57P01-03 (server dimatikan atau belum siap), 53300 (koneksi penuh).
        if (kode.StartsWith("08", StringComparison.Ordinal)
            || kode is PostgresErrorCodes.AdminShutdown or PostgresErrorCodes.CrashShutdown or PostgresErrorCodes.CannotConnectNow)
            return new GalatDataException(PesanTidakTerhubung, pg);
        if (kode == PostgresErrorCodes.TooManyConnections)
            return new GalatDataException(PesanTidakTerhubung + " (terlalu banyak koneksi terbuka ke server)", pg);

        switch (kode)
        {
            case PostgresErrorCodes.UniqueViolation:
                return new GalatDataException(PesanUnik(kendala), pg);
            case PostgresErrorCodes.CheckViolation:
                return new GalatDataException(PesanCek(kendala) is { } cek ? $"Data melanggar aturan: {cek}." : PesanDataTidakValid, pg);
            case PostgresErrorCodes.NotNullViolation:
                return new GalatDataException(
                    LabelKolom(pg.ColumnName) is { } kolom ? $"Data wajib diisi: {kolom}." : "Ada isian wajib yang masih kosong.", pg);
            case PostgresErrorCodes.ForeignKeyViolation:
                if (kendala.Length == 0 && DariFungsiKita(pg)) return new GalatDataException(pg.MessageText, pg);
                return new GalatDataException(PesanFk(kendala), pg);
            case PostgresErrorCodes.InvalidParameterValue:
                return new GalatDataException(DariFungsiKita(pg) ? $"Data tidak valid: {pg.MessageText}" : PesanDataTidakValid, pg);
            case PostgresErrorCodes.InvalidPassword:
            case PostgresErrorCodes.InvalidAuthorizationSpecification:
                return new GalatDataException("Tidak dapat terhubung ke database: username atau password PostgreSQL salah.", pg);
            case PostgresErrorCodes.InvalidCatalogName:
                return new GalatDataException("Tidak dapat terhubung ke database: database belum dibuat.", pg);
            case PostgresErrorCodes.UndefinedFunction:
            case PostgresErrorCodes.UndefinedTable:
            case PostgresErrorCodes.UndefinedColumn:
                return new GalatDataException("Skema database SiagaPanas belum lengkap. Jalankan Siapkan-Database.", pg);
            case PostgresErrorCodes.QueryCanceled:
                return new GalatDataException(PesanTimeout, pg);
            case PostgresErrorCodes.SerializationFailure:
            case PostgresErrorCodes.DeadlockDetected:
                return new GalatDataException("Database sedang sibuk melayani permintaan lain. Coba lagi sebentar lagi.", pg);
            default:
                if (kode.StartsWith("22", StringComparison.Ordinal)) // kelas 22: data di luar jangkauan, terlalu panjang, format salah
                    return new GalatDataException(PesanDataTidakValid, pg);
                // Tak dikenal: pesan server (Inggris) tidak diteruskan ke pengguna; rincian ada di InnerException dan log.
                PencatatGalat.Catat("Galat database tak terduga", pg);
                return new GalatDataException($"Terjadi galat pada database (kode {kode}). Rinciannya dicatat di log galat.", pg);
        }
    }

    private static string PesanUnik(string kendala) => kendala switch
    {
        "pengguna_username_key" => "Username sudah dipakai.",
        "kelompok_rentan_lokasi_id_kategori_key" => "Kategori kelompok rentan tercatat ganda.",
        "pembacaan_cuaca_lokasi_id_waktu_key" => "Pembacaan cuaca untuk jam itu sudah ada.",
        "kota_referensi_nama_key" => "Nama kota sudah ada.",
        "ux_penilaian_risiko" => "Penilaian risiko untuk jam dan metode itu sudah ada.",
        "checklist_aksi_lokasi_id_tanggal_aksi_id_key" => "Aksi itu sudah tercatat pada lokasi dan tanggal tersebut.",
        "ambang_wbgt_profil_peserta_level_key" => "Ambang WBGT untuk profil dan level itu sudah ada.",
        "aksi_rekomendasi_jenis_lokasi_level_urutan_key" => "Urutan aksi rekomendasi itu sudah dipakai.",
        _ => "Data yang sama sudah ada (duplikat).",
    };

    /// <summary>Null jika constraint tidak dikenal (pemanggil memakai pesan umum).</summary>
    private static string? PesanCek(string kendala) => kendala switch
    {
        "ck_kegiatan_waktu" => "waktu selesai harus setelah waktu mulai",
        "ck_kegiatan_durasi" => "durasi kegiatan paling lama 12 jam",
        "ck_kegiatan_olahraga_lengkap" => "jenis olahraga dan profil peserta harus diisi bersama",
        "kegiatan_nama_check" => "nama kegiatan harus 1–100 karakter",
        "kegiatan_jumlah_peserta_check" => "jumlah peserta tidak boleh negatif",
        "pengguna_nama_check" => "nama pengguna harus 1–80 karakter",
        "pengguna_username_check" => "username harus 3–30 karakter huruf kecil, angka, '_' atau '.'",
        "lokasi_nama_check" => "nama lokasi harus 1–80 karakter",
        "lokasi_lat_check" => "lintang harus antara −90 dan 90",
        "lokasi_lon_check" => "bujur harus antara −180 dan 180",
        "kelompok_rentan_jumlah_check" => "jumlah kelompok rentan tidak boleh negatif",
        "insiden_jumlah_orang_check" => "jumlah orang terdampak minimal 1",
        "insiden_tindakan_check" => "tindakan paling banyak 500 karakter",
        "pembacaan_cuaca_suhu_c_check" => "suhu harus antara −50 dan 70 °C",
        "pembacaan_cuaca_kelembapan_check" => "kelembapan harus antara 0 dan 100 %",
        "pembacaan_cuaca_suhu_semu_c_check" => "suhu terasa harus berupa angka hingga",
        "pembacaan_cuaca_indeks_uv_check" => "indeks UV harus berupa angka hingga dan tidak negatif",
        "penilaian_risiko_check" => "level efektif tidak boleh lebih rendah dari level dasar",
        "penilaian_risiko_level_dasar_check" or "penilaian_risiko_level_efektif_check" => "level risiko harus 0–4",
        "penilaian_risiko_metode_check" => "metode penilaian harus heat index atau WBGT",
        _ => null,
    };

    private static string PesanFk(string kendala) => kendala switch
    {
        "kegiatan_lokasi_id_fkey" or "kelompok_rentan_lokasi_id_fkey" or "pembacaan_cuaca_lokasi_id_fkey"
            or "penilaian_risiko_lokasi_id_fkey" or "checklist_aksi_lokasi_id_fkey" or "insiden_lokasi_id_fkey"
            => "Lokasi induk tidak ditemukan (mungkin sudah dihapus).",
        "penilaian_risiko_kegiatan_id_fkey" => "Kegiatan induk tidak ditemukan (mungkin sudah dihapus).",
        "checklist_aksi_aksi_id_fkey" => "Aksi rekomendasi tidak ditemukan.",
        "lokasi_dibuat_oleh_fkey" or "insiden_dicatat_oleh_fkey" or "checklist_aksi_dicentang_oleh_fkey"
            => "Pengguna pencatat tidak ditemukan (mungkin sudah dihapus).",
        "ambang_wbgt_level_fkey" or "aksi_rekomendasi_level_fkey" => "Level risiko tidak dikenal.",
        _ => "Data masih dipakai atau terkait data lain, atau data induknya tidak ada.",
    };

    /// <summary>Null jika kolom tidak dikenal.</summary>
    private static string? LabelKolom(string? kolom) => kolom switch
    {
        "nama" => "nama",
        "username" => "username",
        "password_hash" => "password",
        "peran" => "peran",
        "jenis" => "jenis lokasi",
        "lat" => "lintang",
        "lon" => "bujur",
        "lokasi_id" => "lokasi",
        "mulai" => "waktu mulai",
        "selesai" => "waktu selesai",
        "waktu" => "waktu",
        "suhu_c" => "suhu",
        "kelembapan" => "kelembapan",
        "kategori" => "kategori",
        "jumlah" => "jumlah",
        "jumlah_orang" => "jumlah orang",
        "metode" => "metode penilaian",
        "nilai_c" => "nilai penilaian",
        "level_dasar" or "level_efektif" => "level risiko",
        _ => null,
    };
}
