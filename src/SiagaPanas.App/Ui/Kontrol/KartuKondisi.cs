using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Layanan;

namespace SiagaPanas.App.Ui.Kontrol;

/// <summary>Kartu "Kondisi saat ini": suhu, kelembapan, heat index, lencana level, waktu data, dan label sumber data.</summary>
public sealed class KartuKondisi : Kartu
{
    private readonly Label _suhu = BuatNilai();
    private readonly Label _kelembapan = BuatNilai();
    private readonly Label _heatIndex = BuatNilai();
    private readonly LencanaLevel _lencana = new() { Anchor = AnchorStyles.Left };
    private readonly Label _waktu = Tema.BuatLabel("", sekunder: true);
    private readonly Label _sumber = Tema.BuatLabel("", tebal: true);

    public KartuKondisi()
    {
        Judul = "Kondisi saat ini";

        var tata = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 3,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
        };
        for (int i = 0; i < 4; i++) tata.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        tata.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tata.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tata.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        string[] judul = ["Suhu", "Kelembapan", "Heat index", "Level"];
        for (int i = 0; i < judul.Length; i++)
        {
            var cap = Tema.BuatLabel(judul[i], sekunder: true);
            cap.Font = Tema.Kecil;
            cap.Anchor = AnchorStyles.Left;
            tata.Controls.Add(cap, i, 0);
        }
        tata.Controls.Add(_suhu, 0, 1);
        tata.Controls.Add(_kelembapan, 1, 1);
        tata.Controls.Add(_heatIndex, 2, 1);
        tata.Controls.Add(_lencana, 3, 1);

        var bawah = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 8, 0, 0),
        };
        _waktu.Margin = new Padding(0, 0, 16, 0);
        _sumber.Visible = false;
        bawah.Controls.Add(_waktu);
        bawah.Controls.Add(_sumber);
        tata.Controls.Add(bawah, 0, 2);
        tata.SetColumnSpan(bawah, 4);

        Isi.Controls.Add(tata);
        Kosongkan();
    }

    private static Label BuatNilai() => new()
    {
        AutoSize = true,
        Font = Tema.AngkaBesar,
        ForeColor = Tema.TeksUtama,
        BackColor = Color.Transparent,
        Anchor = AnchorStyles.Left,
        Text = "-",
    };

    /// <summary>Mengosongkan tampilan (belum ada lokasi atau data).</summary>
    public void Kosongkan(string keterangan = "Belum ada data.")
    {
        _suhu.Text = _kelembapan.Text = _heatIndex.Text = "-";
        _lencana.Level = null;
        _waktu.Text = keterangan;
        _sumber.Visible = false;
    }

    public void Tampilkan(HasilKondisi hasil)
    {
        ArgumentNullException.ThrowIfNull(hasil);
        var p = hasil.Pembacaan;
        _suhu.Text = p.SuhuC.ToString("0.0", Tema.Budaya) + " °C";
        _kelembapan.Text = p.Kelembapan.ToString("0", Tema.Budaya) + " %";
        _heatIndex.Text = hasil.Penilaian.NilaiC.ToString("0.0", Tema.Budaya) + " °C";
        _lencana.Level = hasil.Penilaian.LevelEfektif;
        _waktu.Text = "Data pukul " + p.Waktu.ToString("d MMM yyyy HH:mm", Tema.Budaya) + " WIB";

        switch (hasil.Kondisi.Sumber)
        {
            case SumberData.Cache:
                _sumber.Text = "Data terakhir: " + hasil.Kondisi.DiambilPada.LocalDateTime.ToString("d MMM yyyy HH:mm", Tema.Budaya);
                _sumber.ForeColor = Tema.WarnaLevel(Core.Model.LevelRisiko.SangatWaspada);
                _sumber.Visible = true;
                break;
            case SumberData.DataContoh:
                _sumber.Text = "Data contoh";
                _sumber.ForeColor = Tema.Aksen;
                _sumber.Visible = true;
                break;
            default:
                _sumber.Visible = false;
                break;
        }
    }
}
