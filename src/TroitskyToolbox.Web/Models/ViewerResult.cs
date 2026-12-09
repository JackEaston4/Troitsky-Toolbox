using TroitskyToolbox.ModelAnalysis;

namespace TroitskyToolbox.Web.Models;

/// <summary>A completed or failed load from the browser-based model viewer (FR-MA-2, FR-MA-3).
/// The server already validated the file on upload (M7/M18), so this only carries the mesh
/// measurements and timings from stepViewer.js — no <c>StepInspection</c> here; that comes
/// from the selected <c>StoredModel.Inspection</c> (M8) instead.</summary>
// Always either Success or Failure.

// Strict 
public abstract record ViewerResult
{
    private protected ViewerResult() { }

    public sealed record Success(MeshMeasurements Measurements, LoadTimings? Timings) : ViewerResult;

    // Message is shown to the user.
    public sealed record Failure(string Message) : ViewerResult;
}

/// <summary>Raw result shape returned by stepViewer.js's <c>loadModel</c>; normalize it before
/// using it in the UI. A superseded (aborted) load normalizes to <c>null</c> — the caller must
/// ignore it rather than clearing whatever is currently shown (see stepViewer.js header comment).</summary>
// JS only fills in the fields that apply, so everything except Ok can be null.
public sealed record ViewerInteropResult(
    bool Ok, bool? Aborted, string? Error, MeshMeasurements? Measurements, LoadTimings? Timings) {
    /// <summary>Null means "ignore this result" (a newer load superseded it).</summary>
    public ViewerResult? ToViewerResult()
    {
        if (Aborted == true)
        {
            return null;
        }

        if (!Ok)
        {
            return new ViewerResult.Failure(string.IsNullOrWhiteSpace(Error) ? "The model could not be loaded." : Error);
        }

        if (Measurements is null)
        {
            return new ViewerResult.Failure("The viewer returned an incomplete result.");
        }

        return new ViewerResult.Success(Measurements, Timings);
    }
}




