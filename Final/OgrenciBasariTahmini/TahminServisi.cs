using Microsoft.ML;
using Microsoft.ML.Data;

public class TahminServisi
{
    private static readonly Dictionary<string, string> Faktorler = new()
    {
        [nameof(Ogrenci.HaftalikCalismaSaati)] = "Haftalık çalışma saati",
        [nameof(Ogrenci.DevamsizlikYuzdesi)] = "Devamsızlık",
        [nameof(Ogrenci.VizeNotu)] = "Vize notu",
        [nameof(Ogrenci.OdevOrtalamasi)] = "Ödev ortalaması",
        [nameof(Ogrenci.UykuSaati)] = "Uyku süresi",
        [nameof(Ogrenci.GunlukSosyalMedya)] = "Sosyal medya süresi"
    };

    private readonly MLContext ml = new(seed: 1);
    private readonly PredictionEngine<Ogrenci, FinalTahmini> motor;
    private readonly object kilit = new();

    public ModelBilgisi Bilgi { get; }

    public TahminServisi(string veriYolu, string modelYolu)
    {
        var veri = ml.Data.LoadFromTextFile<Ogrenci>(veriYolu, separatorChar: ',', hasHeader: true);
        var bolum = ml.Data.TrainTestSplit(veri, testFraction: 0.2);

        var hazirlik = ml.Transforms.Concatenate("Features", Faktorler.Keys.ToArray())
            .Append(ml.Transforms.NormalizeMinMax("Features"));

        var algoritmalar = new Dictionary<string, IEstimator<ITransformer>>
        {
            ["SDCA (Doğrusal Regresyon)"] = ml.Regression.Trainers.Sdca(),
            ["FastTree (Karar Ağaçları)"] = ml.Regression.Trainers.FastTree(),
            ["FastForest (Rastgele Orman)"] = ml.Regression.Trainers.FastForest()
        };

        var sonuclar = new List<(string Ad, double R2, double Hata, ITransformer Model)>();
        foreach (var (ad, algoritma) in algoritmalar)
        {
            Console.WriteLine($"{ad} eğitiliyor...");
            var model = hazirlik.Append(algoritma).Fit(bolum.TrainSet);
            var metrik = ml.Regression.Evaluate(model.Transform(bolum.TestSet));
            sonuclar.Add((ad, metrik.RSquared, metrik.MeanAbsoluteError, model));
        }

        var enIyi = sonuclar.OrderByDescending(s => s.R2).First();
        ml.Model.Save(enIyi.Model, veri.Schema, modelYolu);
        motor = ml.Model.CreatePredictionEngine<Ogrenci, FinalTahmini>(enIyi.Model);

        var testSonucu = enIyi.Model.Transform(bolum.TestSet);

        var sonAdim = (ISingleFeaturePredictionTransformer<object>)((TransformerChain<ITransformer>)enIyi.Model).LastTransformer;
        var etkiler = ml.Regression.PermutationFeatureImportance(sonAdim, testSonucu, permutationCount: 5);
        var faktorEtkileri = Faktorler.Values
            .Select((ad, i) => new FaktorEtkisi(ad, Math.Abs(etkiler[i].RSquared.Mean)))
            .OrderByDescending(f => f.Etki)
            .ToList();
        var gercekler = testSonucu.GetColumn<float>("Label").ToArray();
        var tahminler = testSonucu.GetColumn<float>("Score").ToArray();

        Bilgi = new ModelBilgisi(
            enIyi.Ad,
            bolum.TrainSet.GetColumn<float>("Label").Count(),
            gercekler.Length,
            sonuclar.Select(s => new AlgoritmaSonucu(s.Ad, s.R2, s.Hata, s.Ad == enIyi.Ad)).ToList(),
            faktorEtkileri,
            gercekler.Zip(tahminler, (g, t) => new TestNoktasi(g, t)).ToList());

        Console.WriteLine($"Seçilen model: {enIyi.Ad} (R² = {enIyi.R2:F3})");
    }

    public TahminSonucu Tahmin(Ogrenci ogrenci)
    {
        float final;
        lock (kilit)
            final = motor.Predict(ogrenci).FinalNotu;

        final = Math.Clamp(final, 0, 100);
        var ortalama = ogrenci.VizeNotu * 0.4 + final * 0.6;

        return new TahminSonucu(Math.Round(final, 1), Math.Round(ortalama, 1), HarfNotu(ortalama), ortalama >= 50);
    }

    private static string HarfNotu(double not) => not switch
    {
        >= 90 => "AA",
        >= 80 => "BA",
        >= 70 => "BB",
        >= 65 => "CB",
        >= 60 => "CC",
        >= 55 => "DC",
        >= 50 => "DD",
        _ => "FF"
    };
}
