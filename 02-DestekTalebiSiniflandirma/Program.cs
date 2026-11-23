using Microsoft.ML;
using Microsoft.ML.Data;
using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var projeKlasoru = new DirectoryInfo(AppContext.BaseDirectory);
while (projeKlasoru.Parent != null && !projeKlasoru.GetFiles("*.csproj").Any())
    projeKlasoru = projeKlasoru.Parent;
if (!projeKlasoru.GetFiles("*.csproj").Any())
    projeKlasoru = new DirectoryInfo(AppContext.BaseDirectory);

var veriYolu = Path.Combine(projeKlasoru.FullName, "Data", "talepler.tsv");
var modelYolu = Path.Combine(AppContext.BaseDirectory, "destek-modeli.zip");

AnsiConsole.Write(new FigletText("Destek Talebi").Color(Color.DeepSkyBlue1));
AnsiConsole.Write(new Rule("[grey]Müşteri mesajını doğru departmana yönlendirme (çok sınıflı sınıflandırma)[/]"));

var ml = new MLContext(seed: 1);

var veri = ml.Data.LoadFromTextFile<Talep>(veriYolu, separatorChar: '\t', hasHeader: true);
var bolum = ml.Data.TrainTestSplit(veri, testFraction: 0.2);

var pipeline = ml.Transforms.Conversion.MapValueToKey("Label", nameof(Talep.Kategori))
    .Append(ml.Transforms.Text.FeaturizeText("Features", nameof(Talep.Metin)))
    .Append(ml.MulticlassClassification.Trainers.SdcaMaximumEntropy())
    .Append(ml.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

ITransformer model = null!;
AnsiConsole.Status().Start("Model eğitiliyor...", _ => model = pipeline.Fit(bolum.TrainSet));

var metrik = ml.MulticlassClassification.Evaluate(model.Transform(bolum.TestSet));

var tablo = new Table().Border(TableBorder.Rounded).Title("[yellow]Test Sonuçları[/]")
    .AddColumn("Metrik").AddColumn(new TableColumn("Değer").RightAligned());
tablo.AddRow("Mikro Doğruluk", $"%{metrik.MicroAccuracy * 100:F1}");
tablo.AddRow("Makro Doğruluk", $"%{metrik.MacroAccuracy * 100:F1}");
tablo.AddRow("Log Loss", $"{metrik.LogLoss:F3}");
AnsiConsole.Write(tablo);

AnsiConsole.MarkupLine("[grey]Karışıklık Matrisi:[/]");
AnsiConsole.WriteLine(metrik.ConfusionMatrix.GetFormattedConfusionTable());

ml.Model.Save(model, veri.Schema, modelYolu);
AnsiConsole.MarkupLine($"[green]Model kaydedildi:[/] {Markup.Escape(modelYolu)}\n");

var kategoriler = KategorileriAl();

var renkler = new Dictionary<string, Color>
{
    ["Teknik"] = Color.DeepSkyBlue1,
    ["Fatura"] = Color.Yellow,
    ["Kargo"] = Color.Orange1,
    ["İade"] = Color.HotPink,
    ["Hesap"] = Color.Green
};

var motor = ml.Model.CreatePredictionEngine<Talep, KategoriTahmini>(model);

while (true)
{
    var metin = AnsiConsole.Prompt(new TextPrompt<string>("[aqua]Müşteri mesajını yaz[/] [grey](çıkmak için Enter)[/]:").AllowEmpty());
    if (string.IsNullOrWhiteSpace(metin)) break;

    var tahmin = motor.Predict(new Talep { Metin = metin });

    var eminDegil = tahmin.Score.Max() < 0.5f;
    var baslik = eminDegil
        ? "[yellow]Model emin değil, müşteri temsilcisine aktarılacak[/]"
        : $"Yönlendirilen departman: [bold]{tahmin.Kategori}[/]";

    var grafik = new BarChart().Width(60).Label(baslik);
    foreach (var (kategori, olasilik) in kategoriler.Zip(tahmin.Score).OrderByDescending(x => x.Second))
        grafik.AddItem(kategori, Math.Round(olasilik * 100, 1), renkler.GetValueOrDefault(kategori, Color.Grey));

    AnsiConsole.Write(grafik);

    if (eminDegil || !AnsiConsole.Confirm("Departman doğru mu?"))
    {
        var dogruKategori = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("[aqua]Doğru departman hangisi?[/]")
            .AddChoices(kategoriler));

        File.AppendAllText(veriYolu, $"{metin.Replace('\t', ' ')}\t{dogruKategori}\n");

        veri = ml.Data.LoadFromTextFile<Talep>(veriYolu, separatorChar: '\t', hasHeader: true);
        AnsiConsole.Status().Start("Model yeni örnekle tekrar eğitiliyor...", _ => model = pipeline.Fit(veri));
        motor = ml.Model.CreatePredictionEngine<Talep, KategoriTahmini>(model);
        kategoriler = KategorileriAl();
        ml.Model.Save(model, veri.Schema, modelYolu);

        AnsiConsole.MarkupLine($"[green]Öğrenildi:[/] bu mesaj artık [bold]{dogruKategori}[/] örneği olarak veride.");
    }

    AnsiConsole.WriteLine();
}

string[] KategorileriAl()
{
    VBuffer<ReadOnlyMemory<char>> etiketler = default;
    model.GetOutputSchema(veri.Schema)["Label"].GetKeyValues(ref etiketler);
    return etiketler.DenseValues().Select(e => e.ToString()).ToArray();
}
