using SiagaPanas.Core.Model;

namespace SiagaPanas.Core.Kontrak;

// Kontrak akses data. Implementasi ada di SiagaPanas.Data. Semua async dengan CancellationToken.

public interface IRepositori<T> where T : class
{
    Task<IReadOnlyList<T>> SemuaAsync(CancellationToken ct = default);
    Task<T?> AmbilAsync(int id, CancellationToken ct = default);

    /// <summary>Insert jika Id == 0, selain itu update. Mengembalikan Id.</summary>
    Task<int> SimpanAsync(T entitas, CancellationToken ct = default);
    Task HapusAsync(int id, CancellationToken ct = default);
}

public interface IRepositoriPengguna : IRepositori<Pengguna>
{
    // SimpanAsync (warisan): Id == 0 = INSERT dengan hash tersimpan di objek (Pengguna.AmbilHashUntukPenyimpanan),
    // jadi jalur pembuatan akun adalah Pengguna.Baru(...) lalu SimpanAsync. Id != 0 = UPDATE username/nama/peran/aktif
    // TANPA mengubah password_hash; ubah password lewat SimpanDenganPasswordAsync.

    Task<Pengguna?> CariUsernameAsync(string username, CancellationToken ct = default);

    /// <summary>Menyimpan pengguna sekaligus mengatur password baru (di-hash dengan PasswordHasher); dipakai untuk ubah/reset password. Mengembalikan Id.</summary>
    Task<int> SimpanDenganPasswordAsync(Pengguna pengguna, string passwordBaru, CancellationToken ct = default);
}

/// <summary>Lokasi dimuat beserta KelompokRentan-nya.</summary>
public interface IRepositoriLokasi : IRepositori<Lokasi>;

public interface IRepositoriKegiatan : IRepositori<Kegiatan>
{
    /// <summary>Kegiatan lokasi yang beririsan dengan [dari, sampai).</summary>
    Task<IReadOnlyList<Kegiatan>> PerLokasiAsync(int lokasiId, DateTime dari, DateTime sampai, CancellationToken ct = default);
    Task UbahStatusAsync(int id, StatusKegiatan status, CancellationToken ct = default);
}

public interface IRepositoriInsiden : IRepositori<Insiden>
{
    Task<IReadOnlyList<Insiden>> PerLokasiAsync(int lokasiId, DateTime dari, DateTime sampai, CancellationToken ct = default);
}

public interface IRepositoriReferensi
{
    Task<IReadOnlyList<AmbangWbgt>> AmbangWbgtAsync(CancellationToken ct = default);
    Task<IReadOnlyList<AksiRekomendasi>> AksiRekomendasiAsync(CancellationToken ct = default);
    Task<IReadOnlyList<KotaReferensi>> KotaReferensiAsync(CancellationToken ct = default);
}

public interface IRepositoriChecklist
{
    /// <summary>Checklist aksi untuk lokasi pada tanggal tertentu; <paramref name="level"/> memilih aksi katalog (fungsi DB butuh level).</summary>
    Task<IReadOnlyList<ItemChecklist>> HarianAsync(int lokasiId, DateOnly tanggal, LevelRisiko level, CancellationToken ct = default);
    Task CentangAsync(int lokasiId, DateOnly tanggal, int aksiId, bool selesai, int penggunaId, CancellationToken ct = default);
}

public interface IRepositoriCuaca
{
    Task UpsertAsync(int lokasiId, IEnumerable<PembacaanCuaca> pembacaan, CancellationToken ct = default);
    Task<IReadOnlyList<PembacaanCuaca>> TerakhirAsync(int lokasiId, DateTime dari, DateTime sampai, CancellationToken ct = default);
    Task SimpanPenilaianAsync(int lokasiId, int? kegiatanId, IEnumerable<PenilaianRisiko> penilaian, CancellationToken ct = default);
}

public interface IRepositoriLaporan
{
    Task<RingkasanBulanan> RingkasanBulananAsync(int lokasiId, int tahun, int bulan, CancellationToken ct = default);
}
