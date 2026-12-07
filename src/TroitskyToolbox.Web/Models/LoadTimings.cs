namespace TroitskyToolbox.Web.Models;

/// <summary>Timing breakdown for one <c>loadModel</c> call (NFR-MA-2). <c>KernelMs</c> is the
/// time spent waiting for the occt WASM kernel on this call (0 once cached).</summary>
public sealed record LoadTimings(
    double DownloadMs,
    double KernelMs,
    double TessellateMs,
    double MeasureMs,
    double RenderMs,
    double TotalMs);
