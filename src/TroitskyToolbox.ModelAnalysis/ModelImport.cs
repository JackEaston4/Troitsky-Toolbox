namespace TroitskyToolbox.ModelAnalysis;


/// <inheritdoc cref="IModelImport"/>
/// <param name="parser">The M18 STEP parser.</param>
/// <param name="maxBytes">Largest accepted file, in bytes.</param>
/// <param name="timeout">How long parsing may run before it is stopped (MA_TIMEOUT, SR-MA-3).</param>
public sealed class ModelImport(IStepParser parser, long maxBytes, TimeSpan timeout) : IModelImport
{
    /// <summary>Accepted file extensions, lower-case.</summary>
    public static readonly IReadOnlyList<string> AllowedExtensions = [".stp", ".step"];

    /// <summary>Binary MB (2^20 bytes), matching the limit shown by the upload page.</summary>
    public const int BytesPerMegabyte = 1_048_576;

    public async Task<StepInspectionResult> ValidateAsync(byte[] content, string fileName, CancellationToken ct = default)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            return Fail(StepErrorKind.UnsupportedExtension,
                $"'{fileName}' is not a STEP file. Only .stp and .step files are accepted.");

        if (content.LongLength > maxBytes)
            return Fail(StepErrorKind.TooLarge,
                $"'{fileName}' is larger than the {maxBytes / BytesPerMegabyte} MB limit.");

        using var timeoutSource = new CancellationTokenSource(timeout);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(timeoutSource.Token, ct);
        try
        {
            return await Task.Run(() => parser.Parse(content, fileName, linked.Token), linked.Token);
        }
        catch (OperationCanceledException) when (timeoutSource.IsCancellationRequested)
        {
            return Fail(StepErrorKind.Timeout,
                $"Processing stopped: the time limit of {timeout.TotalSeconds:0} s was exceeded.");
        }
    }

    private static StepInspectionResult Fail(StepErrorKind kind, string message) =>
        new StepInspectionResult.Failure(new StepError(kind, message));
}
