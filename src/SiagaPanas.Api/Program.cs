var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/api/kesehatan", () => Results.Ok(new { status = "ok", waktu = DateTime.UtcNow }));

app.Run();

/// <summary>Dibuka untuk WebApplicationFactory di project test.</summary>
public partial class Program;
