using System.Reflection;
using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.ML;
using Microsoft.OpenApi.Models;
using MLNetPrediction.Api;

var migrate = args.Contains("--migrate", StringComparer.Ordinal);
var builder = WebApplication.CreateBuilder(args.Where(arg => arg != "--migrate").ToArray());
var sql = builder.Configuration.GetConnectionString("History");
builder.Services.AddSingleton(new HistoryOptions(!string.IsNullOrWhiteSpace(sql)));
if (!string.IsNullOrWhiteSpace(sql)) builder.Services.AddDbContext<HistoryDb>(o => o.UseSqlServer(sql));

var modelPath = Path.Combine(AppContext.BaseDirectory, "MLModel.zip");
builder.Services.AddPredictionEnginePool<ModelInput, ModelOutput>().FromFile(modelPath, watchForChanges: false);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "MLNetPrediction API",
        Version = "v1",
        Description = "Навчальний API прогнозу міцності бетону на стиск за рецептурою та віком зразка. Результат у МПа не замінює лабораторний аналіз."
    });
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, Assembly.GetExecutingAssembly().GetName().Name! + ".xml"));
    options.SchemaFilter<RequestExample>();
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        context.Request.Path.StartsWithSegments("/predict") || context.Request.Path.StartsWithSegments("/history")
        ? RateLimitPartition.GetFixedWindowLimiter("api", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true
        })
        : RateLimitPartition.GetNoLimiter("public-assets"));
});

await using var app = builder.Build();
if (migrate)
{
    if (string.IsNullOrWhiteSpace(sql)) throw new InvalidOperationException("Set ConnectionStrings__History before --migrate.");
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<HistoryDb>().Database.MigrateAsync();
    return;
}

if (!File.Exists(modelPath)) throw new FileNotFoundException("Build the solution with the trained MLModel.zip at the repository root.", modelPath);
_ = app.Services.GetRequiredService<PredictionEnginePool<ModelInput, ModelOutput>>().GetModel();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseRateLimiter();
app.UseSwagger();
app.UseSwaggerUI(options => options.DocumentTitle = "MLNetPrediction • Swagger");
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapControllers();
await app.RunAsync();
