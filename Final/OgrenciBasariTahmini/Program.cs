using System.Diagnostics;

const string Adres = "http://localhost:5050";

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(Adres);
builder.Logging.SetMinimumLevel(LogLevel.Warning);

var app = builder.Build();

var servis = new TahminServisi(
    Path.Combine(app.Environment.ContentRootPath, "Data", "ogrenciler.csv"),
    Path.Combine(app.Environment.ContentRootPath, "ogrenci-modeli.zip"));

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/model", () => servis.Bilgi);
app.MapPost("/api/tahmin", (Ogrenci ogrenci) => servis.Tahmin(ogrenci));

app.Lifetime.ApplicationStarted.Register(() =>
{
    Console.WriteLine($"Uygulama hazır: {Adres}");
    try
    {
        Process.Start(new ProcessStartInfo(Adres) { UseShellExecute = true });
    }
    catch
    {
        Console.WriteLine("Tarayıcı otomatik açılamadı, adresi kendiniz açın.");
    }
});

app.Run();
