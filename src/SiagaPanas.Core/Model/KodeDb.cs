namespace SiagaPanas.Core.Model;

/// <summary>
/// Satu-satunya tempat konversi enum C# ↔ teks kolom PostgreSQL (docs/kontrak-domain.md).
/// <see cref="LevelRisiko"/> dipetakan ke teks angka "0".."4" di sini; kolom aslinya smallint
/// (lihat <see cref="KeAngka"/> dan <see cref="LevelDariAngka"/>).
/// </summary>
public static class KodeDb
{
    private static readonly Dictionary<Type, (Enum Nilai, string Teks)[]> Tabel = new()
    {
        [typeof(Peran)] = [(Peran.Admin, "admin"), (Peran.Petugas, "petugas")],
        [typeof(JenisLokasi)] =
        [
            (JenisLokasi.Sekolah, "sekolah"), (JenisLokasi.Puskesmas, "puskesmas"),
            (JenisLokasi.TempatKerja, "tempat_kerja"), (JenisLokasi.Olahraga, "olahraga"),
        ],
        [typeof(KategoriRentan)] =
        [
            (KategoriRentan.Anak, "anak"), (KategoriRentan.Lansia, "lansia"),
            (KategoriRentan.IbuHamil, "ibu_hamil"), (KategoriRentan.PenyakitKronis, "penyakit_kronis"),
            (KategoriRentan.PekerjaLapangan, "pekerja_lapangan"),
        ],
        [typeof(Intensitas)] =
        [
            (Intensitas.Ringan, "ringan"), (Intensitas.Sedang, "sedang"), (Intensitas.Berat, "berat"),
        ],
        [typeof(JenisOlahraga)] =
        [
            (JenisOlahraga.Lari, "lari"), (JenisOlahraga.SepakBola, "sepak_bola"),
            (JenisOlahraga.Bersepeda, "bersepeda"), (JenisOlahraga.Hiking, "hiking"),
            (JenisOlahraga.Lainnya, "lainnya"),
        ],
        [typeof(ProfilPeserta)] =
        [
            (ProfilPeserta.Terlatih, "terlatih"), (ProfilPeserta.BelumTerlatih, "belum_terlatih"),
        ],
        [typeof(StatusKegiatan)] =
        [
            (StatusKegiatan.Terjadwal, "terjadwal"), (StatusKegiatan.Dipindah, "dipindah"),
            (StatusKegiatan.Dibatalkan, "dibatalkan"), (StatusKegiatan.Selesai, "selesai"),
        ],
        [typeof(KategoriInsiden)] =
        [
            (KategoriInsiden.Pingsan, "pingsan"), (KategoriInsiden.Dehidrasi, "dehidrasi"),
            (KategoriInsiden.KramPanas, "kram_panas"), (KategoriInsiden.KelelahanPanas, "kelelahan_panas"),
            (KategoriInsiden.HeatStroke, "heat_stroke"), (KategoriInsiden.Lainnya, "lainnya"),
        ],
        [typeof(JenisMetode)] = [(JenisMetode.HeatIndex, "heat_index"), (JenisMetode.Wbgt, "wbgt")],
        [typeof(LevelRisiko)] =
        [
            (LevelRisiko.Aman, "0"), (LevelRisiko.Waspada, "1"), (LevelRisiko.SangatWaspada, "2"),
            (LevelRisiko.Bahaya, "3"), (LevelRisiko.BahayaEkstrem, "4"),
        ],
    };

    // Kamus dua arah per tipe enum dibuat sekali.
    private static class Peta<TEnum> where TEnum : struct, Enum
    {
        public static readonly Dictionary<TEnum, string>? KeTeks;
        public static readonly Dictionary<string, TEnum>? DariTeks;

        static Peta()
        {
            if (!Tabel.TryGetValue(typeof(TEnum), out var baris)) return;
            KeTeks = baris.ToDictionary(b => (TEnum)(object)b.Nilai, b => b.Teks);
            DariTeks = baris.ToDictionary(b => b.Teks, b => (TEnum)(object)b.Nilai, StringComparer.Ordinal);
        }
    }

    /// <summary>Nilai enum → teks kolom database. ArgumentException jika enum tidak dipetakan.</summary>
    public static string KeDb<TEnum>(TEnum nilai) where TEnum : struct, Enum
    {
        if (Peta<TEnum>.KeTeks is null)
            throw new ArgumentException($"{typeof(TEnum).Name} tidak disimpan di database.", nameof(nilai));
        return Peta<TEnum>.KeTeks.TryGetValue(nilai, out var teks)
            ? teks
            : throw new ArgumentException($"Nilai {typeof(TEnum).Name} tidak dikenal: {nilai}.", nameof(nilai));
    }

    /// <summary>Teks kolom database → enum. ArgumentException jika teks tidak dikenal (sensitif huruf besar-kecil).</summary>
    public static TEnum DariDb<TEnum>(string teks) where TEnum : struct, Enum
    {
        if (Peta<TEnum>.DariTeks is null)
            throw new ArgumentException($"{typeof(TEnum).Name} tidak disimpan di database.", nameof(teks));
        if (teks is not null && Peta<TEnum>.DariTeks.TryGetValue(teks, out var nilai)) return nilai;
        throw new ArgumentException($"Teks '{teks}' tidak dikenal untuk {typeof(TEnum).Name}.", nameof(teks));
    }

    /// <summary>Level risiko → nilai kolom smallint (0–4).</summary>
    public static short KeAngka(LevelRisiko level) =>
        Enum.IsDefined(level) ? (short)(int)level : throw new ArgumentException($"Level tidak dikenal: {level}.", nameof(level));

    /// <summary>Nilai kolom smallint (0–4) → level risiko.</summary>
    public static LevelRisiko LevelDariAngka(int angka) =>
        angka is >= 0 and <= 4 ? (LevelRisiko)angka : throw new ArgumentException($"Level di luar 0–4: {angka}.", nameof(angka));
}
