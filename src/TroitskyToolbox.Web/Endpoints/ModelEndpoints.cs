using Microsoft.Extensions.Options;
using TroitskyToolbox.ModelAnalysis;
using TroitskyToolbox.Storage;

namespace TroitskyToolbox.Web.Endpoints;

/// <summary>HTTP API for the model library (FR-KR-1, FR-KR-2): upload, list, download.</summary>
// Routes (all under /api):
//   POST /models?name=...    upload a STEP file (used by modelUpload.js)
//   GET  /models             list stored models (for debugging)
//   GET  /models/{id}/content  file bytes for the viewer; ?download=1 downloads it
public static class ModelEndpoints
{
    private const string StepContentType = "application/step";

    public static void MapModelEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder api = app.MapGroup("/api");

        // Upload + validate (M7/M18) + store (M8). Raw body avoids the antiforgery
        // requirement .NET 8+ puts on IFormFile endpoints. FR-MA-1, NFR-MA-1, SR-MA-3.
        api.MapPost("/models", async (HttpRequest request, string name, IModelLibrary library,
            IOptions<ModelAnalysisOptions> options) =>
        {
            // Reject oversized uploads before reading the body.
            ModelAnalysisOptions opts = options.Value;
            if (request.ContentLength is { } declaredLength && declaredLength > opts.MaxUploadBytes)
            {
                return TooLarge(opts);
            }

            // Validates and stores the file; an identical file already stored is reused.
            UploadResult result = await library.UploadModelAsync(request.Body, name, request.HttpContext.RequestAborted);
            // 201 new, 200 duplicate, error JSON otherwise.
            return result switch
            {
                UploadResult.Success success => Results.Json(ToJson(success.Model, success.AlreadyStored),
                    statusCode: success.AlreadyStored ? StatusCodes.Status200OK : StatusCodes.Status201Created),
                UploadResult.Failure failure => Problem(failure.Error),
                _ => throw new InvalidOperationException("Unknown upload result."),
            };
        });

        // List of stored models for the explorer / curl debugging. FR-KR-1.
        api.MapGet("/models", (IModelLibrary library) =>
            Results.Ok(library.ListModels().Select(m => ToJson(m))));

        // Bytes for the browser-side viewer (occt-import-js); ?download=1 adds an attachment
        // disposition with the original file name for the Download button. FR-KR-1.
        api.MapGet("/models/{id:guid}/content", (Guid id, int? download, IModelLibrary library) =>
        {
            StoredModel? model = library.GetModel(id);
            if (model is null)
            {
                return Results.NotFound();
            }

            return download == 1
                ? Results.File(model.Content, StepContentType, model.FileName)
                : Results.File(model.Content, StepContentType);
        });
    }

    // JSON for one model. modelUpload.js reads these names, so don't rename them.
    private static object ToJson(StoredModel m, bool? alreadyStored = null) => alreadyStored is null
        ? new { id = m.Id, fileName = m.FileName, sizeBytes = m.SizeBytes, uploadedAt = m.UploadedAt }
        : new { id = m.Id, fileName = m.FileName, sizeBytes = m.SizeBytes, uploadedAt = m.UploadedAt, alreadyStored = alreadyStored.Value };

    // 413 error for oversized uploads.
    private static IResult TooLarge(ModelAnalysisOptions opts) =>
        Problem(new StepError(StepErrorKind.TooLarge, $"The file is larger than the {opts.MaxUploadMegabytes} MB limit."));

    // Error JSON {kind, message} with a status code based on the error kind.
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
