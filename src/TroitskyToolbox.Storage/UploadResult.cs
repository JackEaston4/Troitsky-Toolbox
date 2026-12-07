using TroitskyToolbox.ModelAnalysis;

namespace TroitskyToolbox.Storage;

/// <summary>Outcome of <see cref="IModelLibrary.UploadModelAsync"/>: either Success or Failure.</summary>
public abstract record UploadResult
{
    // Private constructor: Success and Failure are the only possible results.
    private protected UploadResult() { }

    /// <summary>The model was stored, or an identical one already was.</summary>
    /// <param name="Model">The stored model.</param>
    /// <param name="AlreadyStored">True when the SHA-256 matched an existing model and nothing new was stored.</param>
    public sealed record Success(StoredModel Model, bool AlreadyStored) : UploadResult;

    /// <summary>The file was rejected.</summary>
    /// <param name="Error">Why validation rejected the file.</param>
    public sealed record Failure(StepError Error) : UploadResult;
}
