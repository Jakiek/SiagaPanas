namespace SiagaPanas.Core.Model;

// Semua enum mengikuti docs/kontrak-domain.md. Nilai teks di database ada di KodeDb.

public enum Peran { Admin, Petugas }

public enum JenisLokasi { Sekolah, Puskesmas, TempatKerja, Olahraga }

public enum KategoriRentan { Anak, Lansia, IbuHamil, PenyakitKronis, PekerjaLapangan }

public enum Intensitas { Ringan, Sedang, Berat }

public enum JenisOlahraga { Lari, SepakBola, Bersepeda, Hiking, Lainnya }

public enum ProfilPeserta { Terlatih, BelumTerlatih }

public enum StatusKegiatan { Terjadwal, Dipindah, Dibatalkan, Selesai }

public enum KategoriInsiden { Pingsan, Dehidrasi, KramPanas, KelelahanPanas, HeatStroke, Lainnya }

public enum JenisMetode { HeatIndex, Wbgt }

/// <summary>Level risiko 0–4; disimpan sebagai smallint di database.</summary>
public enum LevelRisiko { Aman = 0, Waspada = 1, SangatWaspada = 2, Bahaya = 3, BahayaEkstrem = 4 }

/// <summary>Halaman utama aplikasi (H1–H7); dipakai oleh Pengguna.MenuTersedia().</summary>
public enum HalamanId { Dashboard, LokasiSaya, JadwalKegiatan, AksiInsiden, JelajahKota, Laporan, Tentang }
