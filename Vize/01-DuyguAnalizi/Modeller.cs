using Microsoft.ML.Data;

public class Yorum
{
    [LoadColumn(0)]
    public string Metin { get; set; } = "";

    [LoadColumn(1), ColumnName("Label")]
    public bool Olumlu { get; set; }
}

public class DuyguTahmini
{
    [ColumnName("PredictedLabel")]
    public bool Olumlu { get; set; }

    public float Probability { get; set; }

    public float Score { get; set; }
}
