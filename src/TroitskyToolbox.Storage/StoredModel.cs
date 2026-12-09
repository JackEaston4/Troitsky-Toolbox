using TroitskyToolbox.ModelAnalysis;

namespace TroitskyToolbox.Storage;

/// <summary>A validated model held by <see cref="IModelLibrary"/> (FR-KR-1, FR-KR-2).</summary>
/// <param name="Id">Unique id, used in the content URL.</param>
/// <param name="FileName">Original file name, shown in the explorer.</param>
/// <param name="Content">The file bytes, served to the 3D viewer and the Download button.</param>
/// <param name="Sha256">Hash of the file bytes, used to detect duplicate uploads.</param>
/// <param name="UploadedAt">When it was stored, shown in the explorer tooltip.</param>
/// <param name="Inspection">Metadata extracted by the STEP parser (M18).</param>
public sealed record StoredModel(
    Guid Id, string FileName, byte[] Content, string Sha256, DateTimeOffset UploadedAt, StepInspection Inspection)
{
    /// <summary>File size, shown in the explorer tooltip.</summary>
    public long SizeBytes => Content.LongLength;
}
