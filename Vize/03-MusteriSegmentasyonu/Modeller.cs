using Microsoft.ML.Data;

public class Musteri
{
    [LoadColumn(0)]
    public int MusteriId { get; set; }

    [LoadColumn(1)]
    public float Yas { get; set; }

    [LoadColumn(2)]
    public float YillikGelir { get; set; }

    [LoadColumn(3)]
    public float HarcamaSkoru { get; set; }
}

public class KumeTahmini
{
    [ColumnName("PredictedLabel")]
    public uint KumeId { get; set; }

    [ColumnName("Score")]
    public float[] Mesafeler { get; set; } = Array.Empty<float>();
}

public class SegmentliMusteri
{
    public int MusteriId { get; set; }
    public float Yas { get; set; }
    public float YillikGelir { get; set; }
    public float HarcamaSkoru { get; set; }

    [ColumnName("PredictedLabel")]
    public uint KumeId { get; set; }
}
