using SiagaPanas.Core.Cuaca;
using SiagaPanas.Core.Model;

namespace SiagaPanas.Tests;

/// <summary>Penyedia cuaca palsu: mengembalikan data tetap, atau melempar jika Galat diisi.</summary>
internal sealed class CuacaPalsu(Func<Koordinat, IReadOnlyList<PembacaanCuaca>>? data = null) : IPenyediaCuaca
{
    public Exception? Galat { get; set; }
    public int Panggilan { get; private set; }
    public int Hari { get; private set; }
    public SumberData Sumber { get; set; } = SumberData.Langsung;
    public DateTimeOffset Diambil { get; set; } = new(2026, 12, 7, 6, 0, 0, TimeSpan.FromHours(7));

    private IReadOnlyList<PembacaanCuaca> Data(Koordinat k) => data?.Invoke(k) ?? DataUji.Rentang(0, 24);

    public Task<HasilPrakiraan> PrakiraanPerJamAsync(Koordinat k, int hari = 7, CancellationToken ct = default)
    {
        Panggilan++; Hari = hari;
        if (Galat is not null) throw Galat;
        return Task.FromResult(new HasilPrakiraan(Data(k), Diambil, Sumber));
    }

    public Task<KondisiSaatIni> KondisiSaatIniAsync(Koordinat k, CancellationToken ct = default)
    {
        Panggilan++;
        if (Galat is not null) throw Galat;
        return Task.FromResult(new KondisiSaatIni(Data(k)[0], Diambil, Sumber));
    }

    public Task<IReadOnlyList<HasilPrakiraan>> PrakiraanBanyakAsync(IReadOnlyList<Koordinat> daftar, int hari = 7, CancellationToken ct = default)
    {
        Panggilan++; Hari = hari;
        if (Galat is not null) throw Galat;
        return Task.FromResult<IReadOnlyList<HasilPrakiraan>>(daftar.Select(k => new HasilPrakiraan(Data(k), Diambil, Sumber)).ToList());
    }
}

/// <summary>HttpMessageHandler palsu untuk menguji klien tanpa jaringan.</summary>
internal sealed class HandlerPalsu(Func<HttpRequestMessage, HttpResponseMessage> balas) : HttpMessageHandler
{
    public List<Uri> Permintaan { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Permintaan.Add(request.RequestUri!);
        return Task.FromResult(balas(request));
    }
}
