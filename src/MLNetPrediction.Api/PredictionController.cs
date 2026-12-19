using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.ML;
using Microsoft.Data.SqlClient;

namespace MLNetPrediction.Api;

[ApiController]
public sealed class PredictionController(
    PredictionEnginePool<ModelInput, ModelOutput> pool,
    HistoryOptions history, IServiceProvider services, TimeProvider clock,
    ILogger<PredictionController> logger) : ControllerBase
{
    /// <summary>Прогнозує міцність бетону на стиск у МПа.</summary>
    [HttpPost("/predict")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(PredictionResponse), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 503)]
    [RequestSizeLimit(8192)]
    public async Task<ActionResult<PredictionResponse>> Predict([FromBody] PredictionRequest request, CancellationToken ct)
    {
        var input = request.ToModelInput();
        var predicted = pool.Predict(input).Strength;
        if (!float.IsFinite(predicted))
            return Problem(title: "Модель повернула некоректний результат.", statusCode: 500);

        var row = new StoredPrediction { Input = input, CreatedAtUtc = clock.GetUtcNow(), PredictedStrengthMpa = predicted };
        if (history.Enabled)
        {
            try
            {
                var db = services.GetRequiredService<HistoryDb>();
                db.Predictions.Add(row);
                await db.SaveChangesAsync(ct);
            }
            catch (Exception e) when (e is SqlException or DbUpdateException)
            {
                logger.LogWarning("Prediction persistence failed ({ExceptionType})", e.GetType().Name);
                return Problem(title: "SQL Server тимчасово недоступний. Прогноз не збережено.", statusCode: 503);
            }
        }

        return Ok(new PredictionResponse(predicted, row.CreatedAtUtc, history.Enabled ? row.Id : null));
    }

    /// <summary>Повертає до 10 найновіших успішних прогнозів (потрібен SQL Server).</summary>
    [HttpGet("/history")]
    [ResponseCache(NoStore = true)]
    [ProducesResponseType(typeof(HistoryEntry[]), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 503)]
    public async Task<ActionResult<HistoryEntry[]>> ReadHistory(CancellationToken ct)
    {
        if (!history.Enabled)
            return Problem(title: "Історію вимкнено. Налаштуйте підключення до SQL Server.", statusCode: 503);

        try
        {
            var rows = await services.GetRequiredService<HistoryDb>().Predictions.AsNoTracking()
                .OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id).Take(10).ToListAsync(ct);
            return Ok(rows.Select(r => new HistoryEntry(r.Id, r.CreatedAtUtc, r.PredictedStrengthMpa, r.Input)).ToArray());
        }
        catch (SqlException e)
        {
            logger.LogWarning("History lookup failed (SQL error {SqlError})", e.Number);
            return Problem(title: "SQL Server тимчасово недоступний.", statusCode: 503);
        }
    }
}
