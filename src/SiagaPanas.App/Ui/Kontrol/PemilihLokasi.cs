using System.ComponentModel;
using SiagaPanas.Core.Kontrak;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Kontrol;

/// <summary>ComboBox lokasi dengan tampilan "Nama (Jenis)". Pilihan dipertahankan (menurut Id) saat dimuat ulang.</summary>
public sealed class PemilihLokasi : ComboBox
{
    private sealed class Butir(Lokasi lokasi)
    {
        public Lokasi Lokasi { get; } = lokasi;
        public override string ToString() => $"{Lokasi.Nama} ({Tema.NamaJenisLokasi(Lokasi.Jenis)})";
    }

    private bool _memuat;

    /// <summary>Dipicu saat lokasi terpilih berganti (oleh pengguna, <see cref="Pilih"/>, atau muat ulang yang mengubah Id).</summary>
    public event EventHandler? LokasiBerubah;

    public PemilihLokasi()
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        Font = Tema.Dasar;
        IntegralHeight = false;
        Width = 320;
        Margin = new Padding(3, 4, 3, 4);
    }

    /// <summary>Lokasi terpilih, atau null jika daftar kosong.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Lokasi? LokasiTerpilih => (SelectedItem as Butir)?.Lokasi;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<Lokasi> Daftar => Items.Cast<Butir>().Select(b => b.Lokasi).ToList();

    public async Task MuatAsync(IRepositoriLokasi repo)
    {
        ArgumentNullException.ThrowIfNull(repo);
        int? idLama = LokasiTerpilih?.Id;
        var daftar = await repo.SemuaAsync();
        if (IsDisposed) return;

        _memuat = true;
        try
        {
            BeginUpdate();
            Items.Clear();
            foreach (var lokasi in daftar.OrderBy(l => l.Nama, StringComparer.CurrentCultureIgnoreCase))
                Items.Add(new Butir(lokasi));
            int indeks = -1;
            if (idLama is not null)
            {
                for (int i = 0; i < Items.Count; i++)
                {
                    if (((Butir)Items[i]!).Lokasi.Id != idLama) continue;
                    indeks = i;
                    break;
                }
            }
            if (indeks < 0 && Items.Count > 0) indeks = 0;
            SelectedIndex = indeks;
        }
        finally
        {
            EndUpdate();
            _memuat = false;
        }

        if (LokasiTerpilih?.Id != idLama) LokasiBerubah?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Memilih lokasi menurut Id. False jika tidak ada.</summary>
    public bool Pilih(int lokasiId)
    {
        for (int i = 0; i < Items.Count; i++)
        {
            if (((Butir)Items[i]!).Lokasi.Id != lokasiId) continue;
            SelectedIndex = i;
            return true;
        }
        return false;
    }

    protected override void OnSelectedIndexChanged(EventArgs e)
    {
        base.OnSelectedIndexChanged(e);
        if (!_memuat) LokasiBerubah?.Invoke(this, EventArgs.Empty);
    }
}
