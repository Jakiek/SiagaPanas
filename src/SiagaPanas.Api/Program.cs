using SiagaPanas.Api;
using SiagaPanas.Core.Cuaca;
using SiagaPanas.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().WithMethods("GET")));

// Database: env SIAGAPANAS_PG_CONNECTION, lalu ConnectionStrings:Postgres. Placeholder atau kosong = tanpa database.
builder.Services.AddSingleton<ISumberReferensi>(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    string? cs = cfg["SIAGAPANAS_PG_CONNECTION"];
    if (string.IsNullOrWhiteSpace(cs)) cs = cfg.GetConnectionString("Postgres");
    bool ada = !string.IsNullOrWhiteSpace(cs) && !cs.Contains("GANTI_PASSWORD", StringComparison.Ordinal);
    return new SumberReferensiDb(ada ? new BasisData(cs!) : null);
});

builder.Services.AddHttpClient("openmeteo", c =>
{
    c.Timeout = TimeSpan.FromSeconds(10);
    c.DefaultRequestHeaders.UserAgent.ParseAdd("SiagaPanas/1.0");
});
builder.Services.AddSingleton<IPenyediaCuaca>(sp => new CachePenyediaCuaca(
    new OpenMeteoPenyediaCuaca(sp.GetRequiredService<IHttpClientFactory>().CreateClient("openmeteo")),
    new CacheBerkasCuaca(AppContext.BaseDirectory)));
builder.Services.AddSingleton<PabrikLayanan>();

var app = builder.Build();

app.PakaiPenangananGalat();
app.UseCors();
app.MapOpenApi();
app.PetakanApi();

app.Run();

/// <summary>Dibuka untuk WebApplicationFactory di project test.</summary>
public partial class Program;
