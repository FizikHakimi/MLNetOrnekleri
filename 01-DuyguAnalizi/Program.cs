using Microsoft.ML;
using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var veriYolu = Path.Combine(AppContext.BaseDirectory, "Data", "yorumlar.tsv");
var modelYolu = Path.Combine(AppContext.BaseDirectory, "duygu-modeli.zip");

AnsiConsole.Write(new FigletText("Duygu Analizi").Color(Color.Green));
AnsiConsole.Write(new Rule("[grey]Ürün yorumlarını olumlu / olumsuz olarak sınıflandırma[/]"));

var ml = new MLContext(seed: 1);

var veri = ml.Data.LoadFromTextFile<Yorum>(veriYolu, separatorChar: '\t', hasHeader: true);
var bolum = ml.Data.TrainTestSplit(veri, testFraction: 0.2);

var pipeline = ml.Transforms.Text.FeaturizeText("Features", nameof(Yorum.Metin))
    .Append(ml.BinaryClassification.Trainers.SdcaLogisticRegression());

ITransformer model = null!;
AnsiConsole.Status().Start("Model eğitiliyor...", _ => model = pipeline.Fit(bolum.TrainSet));

var metrik = ml.BinaryClassification.Evaluate(model.Transform(bolum.TestSet));

var tablo = new Table().Border(TableBorder.Rounded).Title("[yellow]Test Sonuçları[/]")
    .AddColumn("Metrik").AddColumn(new TableColumn("Değer").RightAligned());
tablo.AddRow("Doğruluk (Accuracy)", $"%{metrik.Accuracy * 100:F1}");
tablo.AddRow("AUC", $"{metrik.AreaUnderRocCurve:F3}");
tablo.AddRow("F1 Skoru", $"{metrik.F1Score:F3}");
tablo.AddRow("Kesinlik (Precision)", $"{metrik.PositivePrecision:F3}");
tablo.AddRow("Duyarlılık (Recall)", $"{metrik.PositiveRecall:F3}");
AnsiConsole.Write(tablo);

AnsiConsole.MarkupLine("[grey]Karışıklık Matrisi:[/]");
AnsiConsole.WriteLine(metrik.ConfusionMatrix.GetFormattedConfusionTable());

ml.Model.Save(model, veri.Schema, modelYolu);
AnsiConsole.MarkupLine($"[green]Model kaydedildi:[/] {Markup.Escape(modelYolu)}\n");

var motor = ml.Model.CreatePredictionEngine<Yorum, DuyguTahmini>(model);

AnsiConsole.MarkupLine("[grey]Not: Model ürün yorumlarıyla eğitildi. Konu dışı cümlelerde güven %65'in altında kalırsa KARARSIZ yazar.[/]\n");

while (true)
{
    var metin = AnsiConsole.Prompt(new TextPrompt<string>("[aqua]Bir ürün yorumu yaz[/] [grey](çıkmak için Enter)[/]:").AllowEmpty());
    if (string.IsNullOrWhiteSpace(metin)) break;

    var tahmin = motor.Predict(new Yorum { Metin = metin });
    var olasilik = tahmin.Olumlu ? tahmin.Probability : 1 - tahmin.Probability;
    var renk = tahmin.Olumlu ? Color.Green : Color.Red;
    var sonuc = tahmin.Olumlu ? "OLUMLU" : "OLUMSUZ";

    if (olasilik < 0.65f)
    {
        renk = Color.Yellow;
        sonuc = "KARARSIZ";
    }

    AnsiConsole.Write(new BreakdownChart().Width(50)
        .AddItem("Olumlu", Math.Round(tahmin.Probability * 100, 1), Color.Green)
        .AddItem("Olumsuz", Math.Round((1 - tahmin.Probability) * 100, 1), Color.Red));
    AnsiConsole.Write(new Panel(new Markup($"[bold {renk.ToMarkup()}]{sonuc}[/]  güven: %{olasilik * 100:F1}"))
        .Border(BoxBorder.Rounded).BorderColor(renk));
    AnsiConsole.WriteLine();
}
