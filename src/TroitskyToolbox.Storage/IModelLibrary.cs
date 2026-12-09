namespace TroitskyToolbox.Storage;

/// <summary>
/// M8 Model Library module: stores validated STEP models for the explorer and viewer (FR-KR-1, FR-KR-2).
/// One instance backs the whole app (DI singleton), so implementations must be thread-safe:
/// it is called from many requests at once.
/// </summary>
public interface IModelLibrary
{
    /// <summary>All stored models, sorted by file name (case-insensitive, A–Z).</summary>
    IReadOnlyList<StoredModel> ListModels();

    /// <summary>The stored model with this id, or null if there is none.</summary>
    StoredModel? GetModel(Guid id);

    /// <summary>
    /// Validates the upload through M7/M18 and stores it. If a model with the same SHA-256 is
    /// already stored, returns that model with <c>AlreadyStored = true</c> instead of a second copy.
    /// </summary>
    Task<UploadResult> UploadModelAsync(Stream content, string fileName, CancellationToken ct = default);

    /// <summary>
    /// Imports every <c>.stp</c>/<c>.step</c> file in the sample folder through the same path as
    /// <see cref="UploadModelAsync"/>. A file that fails is reported in the result and does not stop
    /// the rest. Runs at startup and when the explorer's refresh button is pressed.
    /// </summary>
    Task<RefreshResult> RefreshAsync(CancellationToken ct = default);
}
