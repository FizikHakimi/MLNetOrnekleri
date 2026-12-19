using Microsoft.ML.Data;

public class Ogrenci
{
    [LoadColumn(0)]
    public float HaftalikCalismaSaati { get; set; }

    [LoadColumn(1)]
    public float DevamsizlikYuzdesi { get; set; }

    [LoadColumn(2)]
    public float VizeNotu { get; set; }

    [LoadColumn(3)]
    public float OdevOrtalamasi { get; set; }

    [LoadColumn(4)]
    public float UykuSaati { get; set; }

    [LoadColumn(5)]
    public float GunlukSosyalMedya { get; set; }

    [LoadColumn(6), ColumnName("Label")]
    public float FinalNotu { get; set; }
}

public class FinalTahmini
{
    [ColumnName("Score")]
    public float FinalNotu { get; set; }
}

public record AlgoritmaSonucu(string Ad, double R2, double OrtalamaHata, bool Secildi);

public record FaktorEtkisi(string Faktor, double Etki);

public record TestNoktasi(float Gercek, float Tahmin);

public record ModelBilgisi(
    string Algoritma,
    int EgitimSayisi,
    int TestSayisi,
    List<AlgoritmaSonucu> Algoritmalar,
    List<FaktorEtkisi> Faktorler,
    List<TestNoktasi> TestNoktalari);

public record TahminSonucu(double FinalNotu, double Ortalama, string HarfNotu, bool Gecti);
