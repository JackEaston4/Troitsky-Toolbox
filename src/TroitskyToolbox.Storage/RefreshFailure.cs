namespace TroitskyToolbox.Storage;

/// <summary>One sample file that could not be stored, and why.</summary>
/// <param name="FileName">The file's name (not a full path).</param>
/// <param name="Message">The member-facing reason, e.g. the validation error message.</param>
public sealed record RefreshFailure(string FileName, string Message);
