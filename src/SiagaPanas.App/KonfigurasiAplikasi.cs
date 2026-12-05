using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using SiagaPanas.Core.Layanan;

namespace SiagaPanas.App;

/// <summary>
/// Konfigurasi aplikasi desktop. Connection string: env <c>SIAGAPANAS_PG_CONNECTION</c> (menang) atau
/// <c>appsettings.json</c> di samping exe (<c>ConnectionStrings:Postgres</c>). Mode demo: <c>SiagaPanas:PakaiDataContoh</c>.
/// Properti Host/Port/... adalah isi berkas; <see cref="ConnectionString"/> adalah yang dipakai aplikasi.
/// </summary>
public sealed class KonfigurasiAplikasi
{
    public const string NamaEnv = "SIAGAPANAS_PG_CONNECTION";
    public const string PasswordContoh = "GANTI_PASSWORD";

    private string? _connectionStringEnv;
    private List<KeyValuePair<string, string>> _tambahan = [];

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5432;
    public string Database { get; set; } = "siagapanas";
    public string Username { get; set; } = "postgres";
    public string Password { get; set; } = "";
    public bool PakaiDataContoh { get; set; }

    /// <summary>True jika variabel lingkungan aktif dan mengalahkan isi berkas.</summary>
    public bool DariLingkungan => _connectionStringEnv is not null;

    public static string JalurBerkas => Path.Combine(AppContext.BaseDirectory, "appsettings.json");

    /// <summary>Connection string yang dipakai aplikasi: env jika ada, selain itu dirakit dari isian berkas.</summary>
    public string ConnectionString => _connectionStringEnv ?? Rakit(Host, Port, Database, Username, Password, _tambahan);

    /// <summary>True jika host, database, dan user terisi dan password bukan placeholder "GANTI_PASSWORD".</summary>
    public bool Lengkap
    {
        get
        {
            var k = _connectionStringEnv is null ? null : Urai(_connectionStringEnv);
            string host = k?.Host ?? Host, db = k?.Database ?? Database, user = k?.Username ?? Username, pw = k?.Password ?? Password;
            return !string.IsNullOrWhiteSpace(host) && !string.IsNullOrWhiteSpace(db) && !string.IsNullOrWhiteSpace(user)
                && !string.Equals(pw, PasswordContoh, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Merakit connection string dari komponen (nilai yang mengandung ; atau tanda kutip diberi kutip).</summary>
    public static string Bangun(string host, int port, string database, string username, string password) =>
        Rakit(host, port, database, username, password, []);

    /// <summary>Memuat konfigurasi dari berkas dan env. Tidak melempar; berkas rusak dianggap kosong dan dicatat.</summary>
    public static KonfigurasiAplikasi Muat()
    {
        var k = new KonfigurasiAplikasi();
        try
        {
            if (File.Exists(JalurBerkas))
            {
                var opsi = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
                if (JsonNode.Parse(File.ReadAllText(JalurBerkas, Encoding.UTF8), null, opsi) is JsonObject akar)
                {
                    if (akar["ConnectionStrings"] is JsonObject cs && cs["Postgres"] is JsonValue v && v.TryGetValue(out string? teks) && teks is not null)
                        k.Terapkan(Urai(teks));
                    if (akar["SiagaPanas"] is JsonObject app && app["PakaiDataContoh"] is JsonValue m && m.TryGetValue(out bool demo))
                        k.PakaiDataContoh = demo;
                }
            }
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            PencatatGalat.Catat("Gagal membaca appsettings.json", ex);
        }

        string? env = Environment.GetEnvironmentVariable(NamaEnv);
        if (!string.IsNullOrWhiteSpace(env)) k._connectionStringEnv = env;
        return k;
    }

    /// <summary>Menulis appsettings.json (terindentasi) di samping exe; bagian lain berkas dipertahankan. Melempar IOException dkk jika gagal.</summary>
    public void Simpan()
    {
        JsonObject akar = new();
        try
        {
            if (File.Exists(JalurBerkas))
            {
                var opsi = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
                if (JsonNode.Parse(File.ReadAllText(JalurBerkas, Encoding.UTF8), null, opsi) is JsonObject lama) akar = lama;
            }
        }
        catch (JsonException)
        {
            // berkas lama rusak: ditimpa
        }

        if (akar["ConnectionStrings"] is not JsonObject cs) akar["ConnectionStrings"] = cs = new JsonObject();
        cs["Postgres"] = Rakit(Host, Port, Database, Username, Password, _tambahan);
        if (akar["SiagaPanas"] is not JsonObject app) akar["SiagaPanas"] = app = new JsonObject();
        app["PakaiDataContoh"] = PakaiDataContoh;

        string json = akar.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        string sementara = JalurBerkas + ".tmp";
        File.WriteAllText(sementara, json, new UTF8Encoding(false));
        File.Move(sementara, JalurBerkas, overwrite: true);
    }

    private void Terapkan(Komponen k)
    {
        Host = k.Host;
        Port = k.Port;
        Database = k.Database;
        Username = k.Username;
        Password = k.Password;
        _tambahan = k.Tambahan;
    }

    // ---- parser/pembangun manual "Kunci=Nilai;" (App tidak mereferensikan Npgsql secara langsung) ----

    private sealed record Komponen(string Host, int Port, string Database, string Username, string Password,
        List<KeyValuePair<string, string>> Tambahan);

    private static Komponen Urai(string cs)
    {
        string host = "", db = "", user = "", pw = "";
        int port = 5432;
        var tambahan = new List<KeyValuePair<string, string>>();
        int i = 0;
        while (i < cs.Length)
        {
            int sama = cs.IndexOf('=', i);
            if (sama < 0) break;
            string kunci = cs[i..sama].Trim();
            i = sama + 1;
            while (i < cs.Length && cs[i] == ' ') i++;

            var nilai = new StringBuilder();
            if (i < cs.Length && cs[i] is '"' or '\'')
            {
                char kutip = cs[i++];
                while (i < cs.Length)
                {
                    if (cs[i] == kutip)
                    {
                        if (i + 1 < cs.Length && cs[i + 1] == kutip) { nilai.Append(kutip); i += 2; continue; }
                        i++;
                        break;
                    }
                    nilai.Append(cs[i++]);
                }
                while (i < cs.Length && cs[i] != ';') i++;
            }
            else
            {
                int akhir = cs.IndexOf(';', i);
                if (akhir < 0) akhir = cs.Length;
                nilai.Append(cs[i..akhir].Trim());
                i = akhir;
            }
            i++; // lewati ';'

            string teks = nilai.ToString();
            switch (kunci.Replace(" ", "").ToLowerInvariant())
            {
                case "host" or "server": host = teks; break;
                case "port": if (int.TryParse(teks, NumberStyles.None, CultureInfo.InvariantCulture, out int p) && p is >= 1 and <= 65535) port = p; break;
                case "database" or "initialcatalog": db = teks; break;
                case "username" or "userid" or "user" or "uid": user = teks; break;
                case "password" or "pwd": pw = teks; break;
                case "": break;
                default: tambahan.Add(new(kunci, teks)); break;
            }
        }
        return new Komponen(host, port, db, user, pw, tambahan);
    }

    private static string Rakit(string host, int port, string db, string user, string pw, List<KeyValuePair<string, string>> tambahan)
    {
        var sb = new StringBuilder();
        sb.Append("Host=").Append(Kutip(host))
          .Append(";Port=").Append(port.ToString(CultureInfo.InvariantCulture))
          .Append(";Database=").Append(Kutip(db))
          .Append(";Username=").Append(Kutip(user))
          .Append(";Password=").Append(Kutip(pw));
        foreach (var (kunci, nilai) in tambahan) sb.Append(';').Append(kunci).Append('=').Append(Kutip(nilai));
        return sb.ToString();
    }

    private static string Kutip(string nilai)
    {
        nilai ??= "";
        bool perluKutip = nilai.Length > 0 && (nilai.Contains(';') || nilai.Contains('"') || nilai.Contains('\'')
            || nilai != nilai.Trim() || nilai.Contains('='));
        return perluKutip ? "\"" + nilai.Replace("\"", "\"\"") + "\"" : nilai;
    }
}
