using SiagaPanas.App.Ui.Halaman.AksiInsiden;

namespace SiagaPanas.App.Ui.Halaman;

/// <summary>H4 Aksi &amp; Insiden: tab Checklist Harian (aksi per level, langsung tersimpan) dan tab Insiden (catat dan lihat 30 hari terakhir).</summary>
public sealed class AksiInsidenHalaman : HalamanBasis
{
    private readonly TabControl _tab;
    private readonly TabChecklistHarian _checklist;
    private readonly TabInsiden _insiden;
    private readonly bool[] _perluMuat = [true, true];

    public AksiInsidenHalaman(KonteksAplikasi konteks) : base(konteks)
    {
        var k = new KonteksTab(konteks, JalankanAmanAsync, TampilkanInfo, TampilkanPeringatan, TampilkanGalat);
        _checklist = new TabChecklistHarian(k);
        _insiden = new TabInsiden(k);

        _tab = new TabControl { Dock = DockStyle.Fill, Font = Tema.Dasar, Padding = new Point(16, 4) };
        _tab.TabPages.Add(BuatTab("Checklist Harian", _checklist));
        _tab.TabPages.Add(BuatTab("Insiden", _insiden));
        _tab.SelectedIndexChanged += async (_, _) => await JalankanAmanAsync(MuatTabAktifAsync, "Gagal memuat tab.");
        Badan.Controls.Add(_tab);
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public override string Judul => "Aksi & Insiden";

    public override bool PunyaPerubahanBelumDisimpan => _insiden.PunyaPerubahan;

    public override Task MuatAsync()
    {
        _perluMuat[0] = _perluMuat[1] = true;
        return MuatTabAktifAsync();
    }

    /// <summary>Hanya tab yang sedang terbuka yang dimuat (checklist memanggil prakiraan cuaca, jadi tidak perlu dua-duanya sekaligus).</summary>
    private async Task MuatTabAktifAsync()
    {
        int indeks = _tab.SelectedIndex;
        if (indeks < 0 || !_perluMuat[indeks]) return;
        _perluMuat[indeks] = false;
        try
        {
            await (indeks == 0 ? _checklist.MuatAsync() : _insiden.MuatAsync());
        }
        catch
        {
            _perluMuat[indeks] = true; // coba lagi saat tab dibuka ulang
            throw;
        }
    }

    private static TabPage BuatTab(string judul, Control isi)
    {
        var halaman = new TabPage(judul)
        {
            Padding = new Padding(12),
            BackColor = Tema.Latar,
            UseVisualStyleBackColor = false,
        };
        halaman.Controls.Add(isi);
        return halaman;
    }
}
