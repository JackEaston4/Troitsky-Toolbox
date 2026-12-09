using TroitskyToolbox.ModelAnalysis;
using TroitskyToolbox.Storage;

namespace TroitskyToolbox.Web.Endpoints;

/// <summary>HTTP API for the model library (FR-KR-1, FR-KR-2): upload, list, download.</summary>
public static class ModelEndpoints
{
    public static void MapModelEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder api = app.MapGroup("/api");

        // Upload + validate (M7/M18) + store (M8). Raw body avoids the antiforgery
        // requirement .NET 8+ puts on IFormFile endpoints. FR-MA-1, NFR-MA-1, SR-MA-3.
        // Size limit: Kestrel rejects bodies far over it (Program.cs); ModelImport rejects the rest.
        api.MapPost("/models", async (HttpRequest request, string name, IModelLibrary library) =>
        {
            ModelAnalysisOptions opts = options.Value;
            if (request.ContentLength is { } declaredLength && declaredLength > opts.MaxUploadBytes)
            {
                return TooLarge(opts);
            }
                

            UploadResult result = await library.UploadModelAsync(request.Body, name, request.HttpContext.RequestAborted);
            return result switch
            {
                UploadResult.Success success => Results.Json(ToJson(success.Model, success.AlreadyStored),
                    statusCode: success.AlreadyStored ? StatusCodes.Status200OK : StatusCodes.Status201Created),
                UploadResult.Failure failure => Problem(failure.Error),
                _ => throw new InvalidOperationException("Unknown upload result."),
            };
        });

        // List of stored models for the explorer / curl debugging. FR-KR-1.
        api.MapGet("/models", async (IModelLibrary library) =>
        {
            IReadOnlyList<StoredModel> models = await library.ListModelsAsync();
            return Results.Ok(models.Select(m => ToJson(m)));
        });

        // Bytes for the browser-side viewer (occt-import-js); ?download=1 adds an attachment
        // disposition with the original file name for the Download button. FR-KR-1.
        api.MapGet("/models/{id:guid}/content", (Guid id, int? download, IModelLibrary library) =>
        {
            StoredModel? model = await library.GetModelAsync(id);
            if (model is null) { return Results.NotFound(); }

            Stream? stream = await library.OpenContentAsync(id);
            if (stream is null) { return Results.NotFound(); }

            return download == 1
                ? Results.File(model.Content, StepContentType, model.FileName)
                : Results.File(model.Content, StepContentType);
        });
    }

    private static object ToJson(StoredModel m, bool? alreadyStored = null) => alreadyStored is null
        ? new { id = m.Id, fileName = m.FileName, sizeBytes = m.SizeBytes, uploadedAt = m.UploadedAt }
        : new { id = m.Id, fileName = m.FileName, sizeBytes = m.SizeBytes, uploadedAt = m.UploadedAt, alreadyStored = alreadyStored.Value };

    private static IResult TooLarge(ModelAnalysisOptions opts) =>
        Problem(new StepError(StepErrorKind.TooLarge, $"The file is larger than the {opts.MaxUploadMegabytes} MB limit."));

    private static IResult Problem(StepError error) => Results.Json(
        new { kind = error.Kind.ToString(), message = error.Message },
        statusCode: error.Kind switch
        {
            StepErrorKind.UnsupportedExtension => StatusCodes.Status415UnsupportedMediaType,
            StepErrorKind.TooLarge => StatusCodes.Status413PayloadTooLarge,
            StepErrorKind.Timeout => StatusCodes.Status408RequestTimeout,
            _ => StatusCodes.Status400BadRequest,
        });
}
