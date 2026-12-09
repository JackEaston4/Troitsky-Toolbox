namespace TroitskyToolbox.Storage;

/// <summary>Outcome of <see cref="IModelLibrary.RefreshAsync"/>.</summary>
/// <param name="Added">Sample files newly stored.</param>
/// <param name="AlreadyStored">Sample files whose SHA-256 matched a stored model.</param>
/// <param name="Failed">Sample files that could not be stored, with the reason.</param>
public sealed record RefreshResult(int Added, int AlreadyStored, IReadOnlyList<RefreshFailure> Failed);
