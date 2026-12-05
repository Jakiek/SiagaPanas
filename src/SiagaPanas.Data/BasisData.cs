using System.Net.Sockets;
using Npgsql;
using SiagaPanas.Core.Kontrak;
using SiagaPanas.Data.Postgres;

namespace SiagaPanas.Data;

/// <summary>
/// Pintu masuk tunggal Data layer: satu objek per connection string yang memegang semua repositori PostgreSQL.
/// Dipakai aplikasi desktop (KonteksAplikasi) dan Web API. Satu <see cref="NpgsqlDataSource"/> (pool koneksi)
/// per objek; buang objek ini (DisposeAsync) saat aplikasi ditutup atau connection string diganti.
/// </summary>
public sealed class BasisData : IAsyncDisposable
{
    private static readonly TimeSpan BatasWaktuUji = TimeSpan.FromSeconds(10);

    private readonly Lazy<NpgsqlDataSource> _sumber;

    public string ConnectionString { get; }

    public IRepositoriPengguna Pengguna { get; }
    public IRepositoriLokasi Lokasi { get; }
    public IRepositoriKegiatan Kegiatan { get; }
    public IRepositoriInsiden Insiden { get; }
    public IRepositoriReferensi Referensi { get; }
    public IRepositoriChecklist Checklist { get; }
    public IRepositoriCuaca Cuaca { get; }
    public IRepositoriLaporan Laporan { get; }

    /// <summary>
    /// Connection string kosong ditolak (ArgumentException). Connection string yang salah format tidak melempar di sini:
    /// galatnya baru muncul saat dipakai (GalatDataException) atau lewat <see cref="UjiKoneksiAsync"/>.
    /// </summary>
    public BasisData(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Connection string PostgreSQL kosong.", nameof(connectionString));
        ConnectionString = connectionString;
        _sumber = new Lazy<NpgsqlDataSource>(() => NpgsqlDataSource.Create(connectionString), LazyThreadSafetyMode.ExecutionAndPublication);

        var db = new PemanggilFungsi(_sumber);
        Pengguna = new RepositoriPengguna(db);
        Lokasi = new RepositoriLokasi(db);
        Kegiatan = new RepositoriKegiatan(db);
        Insiden = new RepositoriInsiden(db);
        Referensi = new RepositoriReferensi(db);
        Checklist = new RepositoriChecklist(db);
        Cuaca = new RepositoriCuaca(db);
        Laporan = new RepositoriLaporan(db);
    }

    /// <summary>Mencoba membuka koneksi dan memastikan skema SiagaPanas ada. Tidak melempar exception.</summary>
    public async Task<HasilUjiKoneksi> UjiKoneksiAsync(CancellationToken ct = default)
    {
        string host = "?", db = "?", user = "?";
        try
        {
            var b = new NpgsqlConnectionStringBuilder(ConnectionString);
            host = $"{b.Host}:{b.Port}";
            db = b.Database ?? "?";
            user = b.Username ?? "?";

            using var batas = CancellationTokenSource.CreateLinkedTokenSource(ct);
            batas.CancelAfter(BatasWaktuUji);
            try
            {
                await using var k = await _sumber.Value.OpenConnectionAsync(batas.Token);
                string versi = k.PostgreSqlVersion.ToString();

                await using var cmd = new NpgsqlCommand(
                    "SELECT to_regclass('public.pengguna') IS NOT NULL, " +
                    "EXISTS (SELECT 1 FROM pg_proc p JOIN pg_namespace n ON n.oid = p.pronamespace " +
                    "WHERE n.nspname = 'public' AND p.proname = 'st_select_lokasi')", k);
                await using var r = await cmd.ExecuteReaderAsync(batas.Token);
                await r.ReadAsync(batas.Token);
                bool adaTabel = r.GetBoolean(0), adaFungsi = r.GetBoolean(1);

                return adaTabel && adaFungsi
                    ? new HasilUjiKoneksi(true, $"Terhubung ke PostgreSQL {versi}, database '{db}'. Skema SiagaPanas ditemukan.")
                    : new HasilUjiKoneksi(false,
                        $"Terhubung ke PostgreSQL {versi}, tetapi skema SiagaPanas belum lengkap ({(adaTabel ? "fungsi SQL" : "tabel")} tidak ditemukan). Jalankan Siapkan-Database.");
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                return new HasilUjiKoneksi(false, $"Server di {host} tidak menjawab dalam {BatasWaktuUji.TotalSeconds:0} detik.");
            }
        }
        catch (OperationCanceledException)
        {
            return new HasilUjiKoneksi(false, "Uji koneksi dibatalkan.");
        }
        catch (PostgresException pg) when (pg.SqlState is PostgresErrorCodes.InvalidPassword or PostgresErrorCodes.InvalidAuthorizationSpecification)
        {
            return new HasilUjiKoneksi(false, $"Username atau password PostgreSQL salah untuk pengguna '{user}'.");
        }
        catch (PostgresException pg) when (pg.SqlState == PostgresErrorCodes.InvalidCatalogName)
        {
            return new HasilUjiKoneksi(false, $"Database '{db}' belum ada di server {host}. Buat dulu database-nya (lihat Siapkan-Database).");
        }
        catch (PostgresException pg)
        {
            return new HasilUjiKoneksi(false, $"Server menolak koneksi ({pg.SqlState}): {pg.MessageText}");
        }
        catch (Exception e) when (e is NpgsqlException or SocketException or TimeoutException or System.IO.IOException)
        {
            return new HasilUjiKoneksi(false, $"Tidak dapat menjangkau server PostgreSQL di {host}. Pastikan PostgreSQL atau Docker berjalan dan alamat serta port benar.");
        }
        catch (Exception e) when (e is ArgumentException or FormatException or KeyNotFoundException or NotSupportedException)
        {
            return new HasilUjiKoneksi(false, "Connection string tidak valid: " + e.Message);
        }
        catch (Exception e)
        {
            return new HasilUjiKoneksi(false, "Uji koneksi gagal: " + e.Message);
        }
    }

    public ValueTask DisposeAsync() =>
        _sumber.IsValueCreated ? _sumber.Value.DisposeAsync() : ValueTask.CompletedTask;
}

/// <param name="Berhasil">true jika koneksi terbuka dan tabel SiagaPanas ditemukan.</param>
/// <param name="Pesan">Pesan berbahasa Indonesia untuk ditampilkan di Dialog Pengaturan.</param>
public sealed record HasilUjiKoneksi(bool Berhasil, string Pesan);
