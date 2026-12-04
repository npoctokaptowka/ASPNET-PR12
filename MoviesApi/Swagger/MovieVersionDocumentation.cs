using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;
using MoviesApi.Controllers;

namespace MoviesApi.Swagger;

internal static class MovieVersionDocumentation
{
    internal static bool IsMovieAction(ApiDescription description, string? action = null) =>
        description.ActionDescriptor is ControllerActionDescriptor descriptor &&
        descriptor.ControllerTypeInfo.AsType() == typeof(MoviesController) &&
        (action is null || descriptor.MethodInfo.Name == action);

    internal static bool Include(string document, ApiDescription description) => document switch
    {
        "all" => description.GroupName is null or "v1" ||
            (description.GroupName == "v2" && IsMovieAction(description, nameof(MoviesController.GetAllV2))),
        _ => description.GroupName is null || description.GroupName == document
    };

    internal static ApiDescription Resolve(IEnumerable<ApiDescription> descriptions)
    {
        var candidates = descriptions.ToArray();
        if (candidates.Length == 2 &&
            candidates.All(item => item.HttpMethod == "GET" && IsMovieAction(item)) &&
            candidates.SingleOrDefault(item => IsMovieAction(item, nameof(MoviesController.GetAll))) is { } v1 &&
            candidates.Any(item => IsMovieAction(item, nameof(MoviesController.GetAllV2))))
        {
            return v1;
        }

        throw new InvalidOperationException("Конфликт маршрутов Swagger: " +
            string.Join(", ", candidates.Select(item => $"{item.HttpMethod} {item.RelativePath} ({item.ActionDescriptor.DisplayName})")));
    }
}
