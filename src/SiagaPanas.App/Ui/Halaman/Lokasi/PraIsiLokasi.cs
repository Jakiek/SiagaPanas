using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Halaman;

/// <summary>
/// Parameter navigasi untuk <c>KonteksAplikasi.BukaHalaman(HalamanId.LokasiSaya, new PraIsiLokasi(...))</c>:
/// halaman Lokasi Saya membuka form lokasi baru dengan nama dan koordinat sudah terisi (belum disimpan).
/// <see cref="KotaReferensi"/> juga diterima langsung sebagai parameter.
/// </summary>
public sealed record PraIsiLokasi(string Nama, Koordinat Koordinat);
