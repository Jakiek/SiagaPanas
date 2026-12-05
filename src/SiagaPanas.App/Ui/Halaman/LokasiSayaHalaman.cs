namespace SiagaPanas.App.Ui.Halaman;

/// <summary>[STUB Fase 4] Isi halaman diganti pada fase berikutnya.</summary>
public sealed class LokasiSayaHalaman : HalamanBasis
{
    public LokasiSayaHalaman(KonteksAplikasi konteks) : base(konteks)
    {
        Badan.Controls.Add(new Label
        {
            Text = "Sedang dibangun",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = Tema.JudulKartu,
            ForeColor = Tema.TeksSekunder,
        });
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public override string Judul => "Lokasi Saya";

    public override Task MuatAsync() => Task.CompletedTask;
}
