using Microsoft.ML.Data;

public class Talep
{
    [LoadColumn(0)]
    public string Metin { get; set; } = "";

    [LoadColumn(1)]
    public string Kategori { get; set; } = "";
}

public class KategoriTahmini
{
    [ColumnName("PredictedLabel")]
    public string Kategori { get; set; } = "";

    public float[] Score { get; set; } = Array.Empty<float>();
}
