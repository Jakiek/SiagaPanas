using SiagaPanas.App.Ui.Kontrol;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Halaman.Dashboard;

/// <summary>Daftar jam berlevel tinggi hari ini: jam, heat index, dan level berwarna.</summary>
internal sealed class KartuJamBerbahaya : Kartu
{
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill };
    private readonly Label _kosong = new()
    {
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleCenter,
        Font = Tema.Dasar,
        ForeColor = Tema.TeksSekunder,
        BackColor = Color.Transparent,
        Visible = false,
    };

    public KartuJamBerbahaya()
    {
        Judul = "Jam berbahaya hari ini";
        Tema.GayakanGrid(_grid);
        _grid.AllowUserToResizeColumns = false;
        _grid.Columns.Add(Kolom("Jam", 30));
        _grid.Columns.Add(Kolom("Heat index", 40));
        _grid.Columns.Add(Kolom("Level", 55));
        Isi.Controls.Add(_grid);
        Isi.Controls.Add(_kosong);
        Kosongkan("Belum ada data.");
    }

    private static DataGridViewTextBoxColumn Kolom(string judul, float bobot) => new()
    {
        HeaderText = judul,
        FillWeight = bobot,
        SortMode = DataGridViewColumnSortMode.NotSortable,
        MinimumWidth = 50,
    };

    /// <summary>Menampilkan jam (sudah disaring dan diurut). Kosong → "Tidak ada jam berbahaya hari ini".</summary>
    public void Tampilkan(IReadOnlyList<PenilaianRisiko> jam)
    {
        ArgumentNullException.ThrowIfNull(jam);
        if (jam.Count == 0)
        {
            Kosongkan("Tidak ada jam berbahaya hari ini");
            return;
        }

        _grid.SuspendLayout();
        _grid.Rows.Clear();
        foreach (var p in jam)
        {
            int baris = _grid.Rows.Add(
                p.Waktu.ToString("HH:mm", Tema.Budaya),
                p.NilaiC.ToString("0.0", Tema.Budaya) + " °C",
                Tema.NamaLevel(p.LevelEfektif));
            var sel = _grid.Rows[baris].Cells[2];
            var warna = Tema.WarnaLevel(p.LevelEfektif);
            sel.Style.BackColor = warna;
            sel.Style.SelectionBackColor = warna;
            sel.Style.ForeColor = Tema.TeksKontras(warna);
            sel.Style.SelectionForeColor = Tema.TeksKontras(warna);
        }
        _grid.ClearSelection();
        _grid.ResumeLayout();
        _kosong.Visible = false;
        _grid.Visible = true;
    }

    /// <summary>Mengosongkan daftar dan menampilkan <paramref name="pesan"/>.</summary>
    public void Kosongkan(string pesan)
    {
        _grid.Rows.Clear();
        _grid.Visible = false;
        _kosong.Text = pesan;
        _kosong.Visible = true;
    }
}
