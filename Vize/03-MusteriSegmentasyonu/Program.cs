using Microsoft.ML;
using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;

const int KumeSayisi = 5;
var veriYolu = Path.Combine(AppContext.BaseDirectory, "Data", "musteriler.csv");
var ciktiYolu = Path.Combine(AppContext.BaseDirectory, "segmentler.csv");

AnsiConsole.Write(new FigletText("Segmentasyon").Color(Color.MediumPurple));
AnsiConsole.Write(new Rule("[grey]K-Means ile müşteri gruplama (kümeleme)[/]"));

var ml = new MLContext(seed: 1);
var veri = ml.Data.LoadFromTextFile<Musteri>(veriYolu, separatorChar: ',', hasHeader: true);

var pipeline = ml.Transforms.Concatenate("Features",
        nameof(Musteri.Yas), nameof(Musteri.YillikGelir), nameof(Musteri.HarcamaSkoru))
    .Append(ml.Transforms.NormalizeMinMax("Features"))
    .Append(ml.Clustering.Trainers.KMeans("Features", numberOfClusters: KumeSayisi));

ITransformer model = null!;
AnsiConsole.Status().Start("Müşteriler gruplanıyor...", _ => model = pipeline.Fit(veri));

var sonuc = model.Transform(veri);
var metrik = ml.Clustering.Evaluate(sonuc, scoreColumnName: "Score", featureColumnName: "Features");
var musteriler = ml.Data.CreateEnumerable<SegmentliMusteri>(sonuc, reuseRowObject: false).ToList();

var ortGelir = musteriler.Average(m => m.YillikGelir);
var ortSkor = musteriler.Average(m => m.HarcamaSkoru);

var segmentler = musteriler
    .GroupBy(m => m.KumeId)
    .OrderBy(g => g.Key)
    .Select(g => new
    {
        Id = g.Key,
        Sayi = g.Count(),
        Yas = g.Average(m => m.Yas),
        Gelir = g.Average(m => m.YillikGelir),
        Skor = g.Average(m => m.HarcamaSkoru)
    })
    .Select(s => new { s.Id, s.Sayi, s.Yas, s.Gelir, s.Skor, Ad = SegmentAdi(s.Gelir, s.Skor) })
    .ToList();

var renkler = new[] { Color.Green, Color.Orange1, Color.DeepSkyBlue1, Color.HotPink, Color.Yellow, Color.Aqua, Color.Red };

var tablo = new Table().Border(TableBorder.Rounded).Title("[yellow]Bulunan Segmentler[/]")
    .AddColumn("Küme").AddColumn("Segment")
    .AddColumn(new TableColumn("Müşteri").RightAligned())
    .AddColumn(new TableColumn("Ort. Yaş").RightAligned())
    .AddColumn(new TableColumn("Ort. Yıllık Gelir").RightAligned())
    .AddColumn(new TableColumn("Harcama Skoru").RightAligned());

foreach (var s in segmentler)
{
    var renk = renkler[((int)s.Id - 1) % renkler.Length].ToMarkup();
    tablo.AddRow($"[{renk}]{s.Id}[/]", $"[{renk}]{s.Ad}[/]", s.Sayi.ToString(), $"{s.Yas:F0}", $"{s.Gelir * 1000:N0} ₺", $"{s.Skor:F0}");
}
AnsiConsole.Write(tablo);

var grafik = new BarChart().Width(70).Label("[grey]Segment büyüklükleri[/]");
foreach (var s in segmentler)
    grafik.AddItem($"{s.Id} - {s.Ad}", s.Sayi, renkler[((int)s.Id - 1) % renkler.Length]);
AnsiConsole.Write(grafik);

AnsiConsole.MarkupLine($"\n[grey]Davies-Bouldin indeksi:[/] {metrik.DaviesBouldinIndex:F3} [grey](düşük olması iyi)[/]");
AnsiConsole.MarkupLine($"[grey]Ortalama merkez uzaklığı:[/] {metrik.AverageDistance:F3}");

var satirlar = new List<string> { "MusteriId;Yas;YillikGelirBinTL;HarcamaSkoru;Kume;Segment" };
satirlar.AddRange(musteriler.OrderBy(m => m.MusteriId).Select(m =>
    $"{m.MusteriId};{m.Yas};{m.YillikGelir};{m.HarcamaSkoru};{m.KumeId};{segmentler.First(s => s.Id == m.KumeId).Ad}"));
File.WriteAllLines(ciktiYolu, satirlar, new System.Text.UTF8Encoding(true));
AnsiConsole.MarkupLine($"[green]Sonuçlar Excel için kaydedildi:[/] {Markup.Escape(ciktiYolu)}\n");

var motor = ml.Model.CreatePredictionEngine<Musteri, KumeTahmini>(model);

while (AnsiConsole.Confirm("Yeni bir müşterinin segmentini bulmak ister misin?"))
{
    var yeni = new Musteri
    {
        Yas = AnsiConsole.Prompt(new TextPrompt<int>("[aqua]Yaş:[/]")
            .Validate(x => x is >= 18 and <= 90, "18 ile 90 arasında olmalı")),
        YillikGelir = AnsiConsole.Prompt(new TextPrompt<int>("[aqua]Yıllık gelir (₺)[/] [grey](örn. 750000)[/]:")
            .Validate(x => x is >= 50_000 and <= 10_000_000, "50.000 ile 10.000.000 ₺ arasında olmalı")) / 1000f,
        HarcamaSkoru = AnsiConsole.Prompt(new TextPrompt<int>("[aqua]Harcama skoru[/] [grey](1 = çok az, 100 = çok fazla alışveriş)[/]:")
            .Validate(x => x is >= 1 and <= 100, "1 ile 100 arasında olmalı"))
    };

    var tahmin = motor.Predict(yeni);
    var segment = segmentler.First(s => s.Id == tahmin.KumeId);
    var renk = renkler[((int)segment.Id - 1) % renkler.Length];

    AnsiConsole.Write(new Panel(new Markup(
            $"Bu müşteri [bold {renk.ToMarkup()}]{segment.Id} - {segment.Ad}[/] segmentinde.\n" +
            $"[grey]Bu segmentin ortalaması: {segment.Yas:F0} yaş, {segment.Gelir * 1000:N0} ₺ gelir, {segment.Skor:F0} harcama skoru[/]"))
        .Border(BoxBorder.Rounded).BorderColor(renk));
}

string SegmentAdi(double gelir, double skor)
{
    var gelirOrani = gelir / ortGelir;
    var skorOrani = skor / ortSkor;

    if (Math.Abs(skorOrani - 1) < 0.25) return "Standart Müşteri";
    if (gelirOrani >= 1 && skorOrani > 1) return "VIP Müşteri";
    if (gelirOrani >= 1) return "Temkinli Varlıklı";
    if (skorOrani > 1) return "Harcamayı Seven";
    return "Tutumlu Müşteri";
}
