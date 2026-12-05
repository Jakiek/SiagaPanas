using Npgsql;
using SiagaPanas.Core.Keamanan;
using SiagaPanas.Core.Kontrak;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Data.Postgres;

internal sealed class RepositoriPengguna(PemanggilFungsi db) : RepositoriBasis<Pengguna>(db), IRepositoriPengguna
{
    protected override string NamaEntitas => "Pengguna";
    protected override string FungsiHapus => "st_delete_pengguna";
    protected override int AmbilId(Pengguna e) => e.Id;
    protected override void TetapkanId(Pengguna e, int id) => e.Id = id;

    // Objek Pengguna memuat hash password (hanya di memori, sesuai model) supaya bisa memverifikasi password
    // (mis. ubah password). Daftar dimuat dengan SATU kueri (st_select_pengguna_lengkap), bukan satu per username.
    public override async Task<IReadOnlyList<Pengguna>> SemuaAsync(CancellationToken ct = default) =>
        await JalankanFungsiAsync("st_select_pengguna_lengkap", _ => { }, PetaLengkap, ct);

    public override async Task<Pengguna?> AmbilAsync(int id, CancellationToken ct = default) =>
        (await SemuaAsync(ct)).FirstOrDefault(p => p.Id == id); // jumlah akun kecil; satu kueri yang konsisten

    public async Task<Pengguna?> CariUsernameAsync(string username, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(username);
        await using var s = await BukaKoneksiAsync(false, ct);
        return await PerUsernameAsync(s, username, ct);
    }

    protected override async Task<int> InsertInternalAsync(Pengguna e, CancellationToken ct) =>
        await SkalarAsync<int>("st_insert_pengguna", p => p
            .Teks("p_username", e.Username)
            .Teks("p_password_hash", e.AmbilHashUntukPenyimpanan())
            .Teks("p_nama", e.Nama)
            .Teks("p_peran", KodeDb.KeDb(e.Peran))
            .Bool("p_aktif", e.Aktif), ct);

    protected override Task<int> UpdateInternalAsync(Pengguna e, CancellationToken ct) =>
        SkalarAsync<int>("st_update_pengguna", p => TulisUbah(p, e), ct);

    /// <summary>
    /// Menyimpan pengguna dan mengganti hash password di database dalam satu transaksi. Objek <paramref name="pengguna"/>
    /// yang dipegang pemanggil TIDAK diperbarui (hash di dalamnya tetap yang lama; hanya <c>Id</c> diisi untuk pengguna baru).
    /// Pemanggil harus memuat ulang (<c>AmbilAsync</c> atau <c>CariUsernameAsync</c>) sebelum memanggil
    /// <c>VerifikasiPassword</c> atau menyimpan lagi lewat <c>SimpanAsync</c> dengan objek lama, karena objek lama
    /// masih membawa hash lama.
    /// </summary>
    public async Task<int> SimpanDenganPasswordAsync(Pengguna pengguna, string passwordBaru, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(pengguna);
        if (PasswordHasher.ValidasiPassword(passwordBaru) is { } galat) throw new ArgumentException(galat, nameof(passwordBaru));
        string hash = PasswordHasher.Buat(passwordBaru);

        await using var s = await BukaKoneksiAsync(true, ct);
        int id = pengguna.Id;
        if (id == 0)
        {
            id = await s.SkalarAsync<int>("st_insert_pengguna", p => p
                .Teks("p_username", pengguna.Username)
                .Teks("p_password_hash", hash)
                .Teks("p_nama", pengguna.Nama)
                .Teks("p_peran", KodeDb.KeDb(pengguna.Peran))
                .Bool("p_aktif", pengguna.Aktif), ct);
        }
        else
        {
            if (await s.SkalarAsync<int>("st_update_pengguna", p => TulisUbah(p, pengguna), ct) == 0) throw TidakDitemukan(id);
            if (await s.SkalarAsync<int>("st_update_password", p => p.Int("p_id", id).Teks("p_password_hash", hash), ct) == 0)
                throw TidakDitemukan(id);
        }
        await s.KomitAsync(ct);
        pengguna.Id = id;
        return id;
    }

    private static void TulisUbah(NpgsqlParameterCollection p, Pengguna e) => p
        .Int("p_id", e.Id)
        .Teks("p_username", e.Username)
        .Teks("p_nama", e.Nama)
        .Teks("p_peran", KodeDb.KeDb(e.Peran))
        .Bool("p_aktif", e.Aktif);

    private static Pengguna PetaLengkap(NpgsqlDataReader r) =>
        Pengguna.Buat(r.Int("id"), r.Teks("username"), r.Teks("nama"), KodeDb.DariDb<Peran>(r.Teks("peran")),
            r.Teks("password_hash"), r.Bool("aktif"));

    private static async Task<Pengguna?> PerUsernameAsync(SesiDb s, string username, CancellationToken ct)
    {
        var hasil = await s.JalankanFungsiAsync("st_select_pengguna_by_username", p => p.Teks("p_username", username),
            PetaLengkap, ct, "Pengguna");
        return hasil.Count == 0 ? null : hasil[0];
    }
}
