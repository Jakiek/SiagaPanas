using SiagaPanas.App.Ui.Kontrol;
using SiagaPanas.Core.Model;

namespace SiagaPanas.App.Ui.Halaman.Dashboard;

/// <summary>Daftar kegiatan 7 hari ke depan yang bentrok dengan cuaca atau yang data cuacanya belum lengkap. Klik dua kali membuka Jadwal Kegiatan.</summary>
internal sealed class KartuKegiatanBentrok : Kartu
{
    private const string TeksDataBelumLengkap = "Data cuaca belum lengkap";
    private static readonly Font FontMiring = new(Tema.Kecil, FontStyle.Italic); // dipakai bersama, tidak di-Dispose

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
    private readonly Label _catatan = new()
    {
        Dock = DockStyle.Bottom,
        AutoSize = true,
        Font = Tema.Kecil,
        ForeColor = Tema.TeksSekunder,
        BackColor = Color.Transparent,
        Text = "* " + TeksDataBelumLengkap + ". Klik dua kali untuk membuka Jadwal Kegiatan.",
        Padding = new Padding(0, 4, 0, 0),
        Visible = false,
    };

    /// <summary>Dipicu saat pengguna klik dua kali sebuah baris.</summary>
    public event EventHandler<Kegiatan>? KegiatanDibuka;

    public KartuKegiatanBentrok()
    {
        Judul = "Kegiatan bentrok 7 hari ke depan";
        Tema.GayakanGrid(_grid);
        _grid.AllowUserToResizeColumns = false;
        _grid.RowTemplate.Height = 40;
        _grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        _grid.DefaultCellStyle.Font = Tema.Kecil;
        _grid.Columns.Add(Kolom("Kegiatan (metode)", 40));
        _grid.Columns.Add(Kolom("Waktu", 30));
        _grid.Columns.Add(Kolom("Level", 30));
        _grid.CellDoubleClick += SaatDuaKali;
        _grid.KeyDown += SaatTombol;

        Isi.Controls.Add(_grid);
        Isi.Controls.Add(_kosong);
        Isi.Controls.Add(_catatan);
        Kosongkan("Belum ada data.");
    }

    private static DataGridViewTextBoxColumn Kolom(string judul, float bobot) => new()
    {
        HeaderText = judul,
        FillWeight = bobot,
        SortMode = DataGridViewColumnSortMode.NotSortable,
        MinimumWidth = 60,
    };

    public void Tampilkan(IReadOnlyList<BarisKegiatan> baris)
    {
        ArgumentNullException.ThrowIfNull(baris);
        if (baris.Count == 0)
        {
            Kosongkan("Tidak ada kegiatan bentrok 7 hari ke depan");
            return;
        }

        _grid.SuspendLayout();
        _grid.Rows.Clear();
        bool adaBintang = false;
        foreach (var b in baris)
        {
            var k = b.Kegiatan;
            string metode = b.Hasil is null ? "" : $" ({NamaMetode(b.Hasil.Metode)})";
            int indeks = _grid.Rows.Add($"{k.Nama}{metode}", FormatWaktu(k), "");
            var baris0 = _grid.Rows[indeks];
            baris0.Tag = k;
            var selLevel = baris0.Cells[2];

            if (b.Bentrok)
            {
                var level = b.Hasil!.LevelTertinggi;
                var warna = Tema.WarnaLevel(level);
                selLevel.Value = Tema.NamaLevel(level) + (b.DataLengkap ? "" : " *");
                selLevel.Style.BackColor = selLevel.Style.SelectionBackColor = warna;
                selLevel.Style.ForeColor = selLevel.Style.SelectionForeColor = Tema.TeksKontras(warna);
                adaBintang |= !b.DataLengkap;
                selLevel.ToolTipText = $"{b.Hasil.JamBermasalah.Count} jam bermasalah"
                    + (b.DataLengkap ? "" : $"; {TeksDataBelumLengkap.ToLowerInvariant()}");
            }
            else
            {
                selLevel.Value = TeksDataBelumLengkap;
                selLevel.Style.ForeColor = selLevel.Style.SelectionForeColor = Tema.TeksSekunder;
                selLevel.Style.Font = FontMiring;
                selLevel.ToolTipText = b.Hasil is null
                    ? "Prakiraan cuaca tidak dapat diambil."
                    : $"{b.Hasil.JamTanpaData} jam kegiatan belum punya data cuaca.";
            }
        }
        _grid.ClearSelection();
        _grid.ResumeLayout();
        _catatan.Visible = adaBintang;
        _kosong.Visible = false;
        _grid.Visible = true;
    }

    public void Kosongkan(string pesan)
    {
        _grid.Rows.Clear();
        _grid.Visible = false;
        _catatan.Visible = false;
        _kosong.Text = pesan;
        _kosong.Visible = true;
    }

    private static string NamaMetode(JenisMetode metode) => metode == JenisMetode.Wbgt ? "WBGT" : "Heat index";

    private static string FormatWaktu(Kegiatan k)
    {
        string mulai = k.Mulai.ToString("ddd d MMM HH:mm", Tema.Budaya);
        string selesai = k.Selesai.Date == k.Mulai.Date
            ? k.Selesai.ToString("HH:mm", Tema.Budaya)
            : k.Selesai.ToString("d MMM HH:mm", Tema.Budaya);
        return $"{mulai}–{selesai}";
    }

    private void SaatDuaKali(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0) Buka(e.RowIndex);
    }

    private void SaatTombol(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter || _grid.CurrentRow is null) return;
        e.Handled = true;
        Buka(_grid.CurrentRow.Index);
    }

    private void Buka(int indeks)
    {
        if (indeks >= 0 && indeks < _grid.Rows.Count && _grid.Rows[indeks].Tag is Kegiatan k)
            KegiatanDibuka?.Invoke(this, k);
    }
}
