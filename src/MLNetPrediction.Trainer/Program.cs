using System.Globalization;
using System.Text.Json;
using Microsoft.ML;
using Microsoft.ML.AutoML;
using Microsoft.ML.Data;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;

var csv = args.ElementAtOrDefault(0) ?? "data/concrete.csv";
var modelPath = args.ElementAtOrDefault(1) ?? "MLModel.zip";
var metricsPath = args.ElementAtOrDefault(2) ?? "data/metrics.json";
var trainingSeconds = args.Length > 3 ? uint.Parse(args[3], CultureInfo.InvariantCulture) : 35;
const int seed = 42;
var ml = new MLContext(seed);
var raw = ml.Data.LoadFromTextFile<ConcreteSample>(csv, hasHeader: true, separatorChar: ',');
var samples = ml.Data.CreateEnumerable<ConcreteSample>(raw, reuseRowObject: false).ToArray();

// Every identical combination of the eight inputs stays in one split.
var random = new Random(seed);
var groups = samples.GroupBy(x => (x.Cement, x.BlastFurnaceSlag, x.FlyAsh, x.Water,
    x.Superplasticizer, x.CoarseAggregate, x.FineAggregate, x.Age))
    .OrderBy(_ => random.Next()).ToArray();
int nTest = (int)Math.Round(groups.Length * .20);
int nValidation = (int)Math.Round(groups.Length * .16);
var testRows = groups.Take(nTest).SelectMany(g => g).ToArray();
var validationRows = groups.Skip(nTest).Take(nValidation).SelectMany(g => g).ToArray();
var trainRows = groups.Skip(nTest + nValidation).SelectMany(g => g).ToArray();
IDataView train = ml.Data.LoadFromEnumerable(trainRows);
IDataView validation = ml.Data.LoadFromEnumerable(validationRows);
IDataView test = ml.Data.LoadFromEnumerable(testRows);

Console.WriteLine("ML.NET AutoML | Concrete Compressive Strength");
Console.WriteLine($"Rows: {samples.Length} | Train: {trainRows.Length} | Validation: {validationRows.Length} | Test: {testRows.Length} | Seed: {seed}");
Console.WriteLine($"Starting AutoML: {trainingSeconds} s budget; selecting by lowest validation RMSE.");
Console.WriteLine("The test partition is not passed to AutoML.");
var settings = new RegressionExperimentSettings
{
    MaxExperimentTimeInSeconds = trainingSeconds,
    OptimizingMetric = RegressionMetric.RootMeanSquaredError
};
settings.Trainers.Clear();
settings.Trainers.Add(RegressionTrainer.FastTree);
settings.Trainers.Add(RegressionTrainer.FastForest);
settings.Trainers.Add(RegressionTrainer.LightGbm);
settings.Trainers.Add(RegressionTrainer.LbfgsPoissonRegression);
settings.Trainers.Add(RegressionTrainer.StochasticDualCoordinateAscent);
var experiment = ml.Auto().CreateRegressionExperiment(settings);
var result = experiment.Execute(train, validation, labelColumnName: nameof(ConcreteSample.Strength),
    progressHandler: new InlineProgress());
var best = result.BestRun ?? throw new InvalidOperationException("AutoML did not produce a usable model.");

static Metrics Measure(RegressionMetrics m) => new(m.RSquared, m.MeanAbsoluteError, m.RootMeanSquaredError);
var candidates = result.RunDetails.Where(r => r.Model is not null && r.ValidationMetrics is not null
        && double.IsFinite(r.ValidationMetrics.RootMeanSquaredError))
    .GroupBy(r => Names.Algorithm(r.TrainerName)).Select(g => g.MinBy(r => r.ValidationMetrics.RootMeanSquaredError)!)
    .OrderBy(r => r.ValidationMetrics.RootMeanSquaredError)
    .Select(r => new Candidate(Names.Algorithm(r.TrainerName), Measure(r.ValidationMetrics),
        Measure(ml.Regression.Evaluate(r.Model.Transform(test), labelColumnName: nameof(ConcreteSample.Strength))))).ToArray();
if (candidates.Length < 2) throw new InvalidOperationException("Fewer than two distinct trainers completed; increase the time budget.");
var winner = Measure(ml.Regression.Evaluate(best.Model.Transform(test), labelColumnName: nameof(ConcreteSample.Strength)));
Console.WriteLine();
Console.WriteLine("Held-out test metrics (each trainer's best validation run)");
Console.WriteLine($"{"Trainer",-28} {"Validation RMSE",15} {"Test R2",10} {"Test MAE",10} {"Test RMSE",10}");
foreach (var c in candidates)
{
    Console.WriteLine($"{c.Trainer,-28} {c.Validation.Rmse,15:F4} {c.Test.R2,10:F4} {c.Test.Mae,10:F4} {c.Test.Rmse,10:F4}");
}

ml.Model.Save(best.Model, train.Schema, modelPath);
var json = JsonSerializer.Serialize(new
{
    seed, trainingSeconds, totalRows = samples.Length, trainRows = trainRows.Length, validationRows = validationRows.Length,
    testRows = testRows.Length, distinctInputGroups = groups.Length, selectionMetric = "Validation RMSE",
    selected = new Candidate(Names.Algorithm(best.TrainerName), Measure(best.ValidationMetrics), winner), candidates
}, new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
File.WriteAllText(metricsPath, json + Environment.NewLine);
Console.WriteLine();
Console.WriteLine($"Selected by validation: {Names.Algorithm(best.TrainerName)} | Test R2={winner.R2:F4} MAE={winner.Mae:F4} MPa RMSE={winner.Rmse:F4} MPa");
Console.WriteLine($"Saved {modelPath} and {metricsPath}.");

internal static class Names
{
    public static string Algorithm(string pipeline)
    {
        var name = pipeline.Split("=>")[^1];
        return name.EndsWith("Regression", StringComparison.Ordinal) ? name[..^10] : name;
    }
}

internal sealed class InlineProgress : IProgress<RunDetail<RegressionMetrics>>
{
    private int count;
    public void Report(RunDetail<RegressionMetrics> run)
    {
        if (run.ValidationMetrics is { } m)
            Console.WriteLine($"Trial {Interlocked.Increment(ref count):D3}: {Names.Algorithm(run.TrainerName),-24} validation RMSE={m.RootMeanSquaredError:F4}");
        else
            Console.WriteLine($"Trial {Interlocked.Increment(ref count):D3}: {Names.Algorithm(run.TrainerName),-24} failed: {run.Exception?.GetType().Name}");
    }
}
internal sealed record Metrics(double R2, double Mae, double Rmse);
internal sealed record Candidate(string Trainer, Metrics Validation, Metrics Test);
internal sealed class ConcreteSample
{
    [LoadColumn(0)] public float Cement { get; set; }
    [LoadColumn(1)] public float BlastFurnaceSlag { get; set; }
    [LoadColumn(2)] public float FlyAsh { get; set; }
    [LoadColumn(3)] public float Water { get; set; }
    [LoadColumn(4)] public float Superplasticizer { get; set; }
    [LoadColumn(5)] public float CoarseAggregate { get; set; }
    [LoadColumn(6)] public float FineAggregate { get; set; }
    [LoadColumn(7)] public float Age { get; set; }
    [LoadColumn(8)] public float Strength { get; set; }
}
