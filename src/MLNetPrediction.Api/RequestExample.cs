using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace MLNetPrediction.Api;

public sealed class RequestExample : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (context.Type != typeof(PredictionRequest)) return;
        schema.Example = new OpenApiObject
        {
            ["cement"] = new OpenApiFloat(300),
            ["blastFurnaceSlag"] = new OpenApiFloat(50),
            ["flyAsh"] = new OpenApiFloat(30),
            ["water"] = new OpenApiFloat(180),
            ["superplasticizer"] = new OpenApiFloat(5),
            ["coarseAggregate"] = new OpenApiFloat(1000),
            ["fineAggregate"] = new OpenApiFloat(780),
            ["age"] = new OpenApiInteger(28)
        };
    }
}
