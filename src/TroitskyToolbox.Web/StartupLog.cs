namespace TroitskyToolbox.Web;

/// <summary>Startup log messages, source-generated with [LoggerMessage] (required by CA1848/CA1873).</summary>
internal static partial class StartupLog
{
    [LoggerMessage(Level = LogLevel.Information,
        Message = "Sample folder sync at startup: added {Added}, already stored {AlreadyStored}, failed {FailedCount}")]
    public static partial void SampleSyncCompleted(this ILogger logger, int added, int alreadyStored, int failedCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sample file '{FileName}' failed to import: {Message}")]
    public static partial void SampleImportFailed(this ILogger logger, string fileName, string message);
}
