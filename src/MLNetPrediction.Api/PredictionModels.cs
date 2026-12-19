using System.ComponentModel.DataAnnotations;
using Microsoft.ML.Data;

namespace MLNetPrediction.Api;

public sealed class PredictionRequest
{
    /// <summary>Цемент, кг/м³.</summary>
    [Required, Range(100, 550)] public float? Cement { get; init; }
    /// <summary>Доменний шлак, кг/м³. Може дорівнювати нулю.</summary>
    [Required, Range(0, 360)] public float? BlastFurnaceSlag { get; init; }
    /// <summary>Зола-винесення, кг/м³. Може дорівнювати нулю.</summary>
    [Required, Range(0, 205)] public float? FlyAsh { get; init; }
    /// <summary>Вода, кг/м³.</summary>
    [Required, Range(120, 250)] public float? Water { get; init; }
    /// <summary>Суперпластифікатор, кг/м³. Може дорівнювати нулю.</summary>
    [Required, Range(0, 35)] public float? Superplasticizer { get; init; }
    /// <summary>Крупний заповнювач, кг/м³.</summary>
    [Required, Range(800, 1150)] public float? CoarseAggregate { get; init; }
    /// <summary>Дрібний заповнювач, кг/м³.</summary>
    [Required, Range(590, 1000)] public float? FineAggregate { get; init; }
    /// <summary>Вік зразка, цілі дні.</summary>
    [Required, Range(1, 365)] public int? Age { get; init; }

    public ModelInput ToModelInput() => new()
    {
        Cement = Cement!.Value, BlastFurnaceSlag = BlastFurnaceSlag!.Value, FlyAsh = FlyAsh!.Value,
        Water = Water!.Value, Superplasticizer = Superplasticizer!.Value, CoarseAggregate = CoarseAggregate!.Value,
        FineAggregate = FineAggregate!.Value, Age = Age!.Value
    };
}

public class ModelInput
{
    public float Cement { get; set; }
    public float BlastFurnaceSlag { get; set; }
    public float FlyAsh { get; set; }
    public float Water { get; set; }
    public float Superplasticizer { get; set; }
    public float CoarseAggregate { get; set; }
    public float FineAggregate { get; set; }
    public float Age { get; set; }
}

public sealed class ModelOutput
{
    [ColumnName("Score")] public float Strength { get; set; }
}

public sealed record PredictionResponse(float PredictedStrengthMpa, DateTimeOffset CreatedAtUtc, long? HistoryId);
public sealed record HistoryEntry(long Id, DateTimeOffset CreatedAtUtc, float PredictedStrengthMpa, ModelInput Input);
