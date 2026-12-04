using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace MoviesApi.Swagger;

public sealed class ApiVersionDropdownOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.Parameters ??= [];
        for (var i = operation.Parameters.Count - 1; i >= 0; i--)
        {
            if (operation.Parameters[i].Name == "api-version" && operation.Parameters[i].In == ParameterLocation.Query)
                operation.Parameters.RemoveAt(i);
        }

        if (!MovieVersionDocumentation.IsMovieAction(context.ApiDescription)) return;

        var versions = context.Document.Info.Version switch
        {
            "1.0" => new[] { "1.0" },
            "2.0" => new[] { "2.0" },
            _ => new[] { "1.0", "2.0" }
        };

        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "api-version",
            In = ParameterLocation.Query,
            Required = true,
            Description = "Версия контракта API.",
            Schema = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Enum = versions.Select(version => (JsonNode)JsonValue.Create(version)!).ToList()
            }
        });

        if (versions.Length == 2 &&
            MovieVersionDocumentation.IsMovieAction(context.ApiDescription, nameof(Controllers.MoviesController.GetAll)))
        {
            operation.Description = "В 1.0 возвращается массив фильмов. В 2.0 возвращается объект с items и pagination. Для схемы 2.0 выберите документ Movies API 2.0.";
        }
    }
}
