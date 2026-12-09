using System.ComponentModel.DataAnnotations;

namespace TroitskyToolbox.Web;

/// <summary>Settings for the Model Analysis endpoints, bound from the "ModelAnalysis" config section.</summary>
// Values come from appsettings.json; anything missing uses the default below.
public sealed class ModelAnalysisOptions
{
    public const string Section = "ModelAnalysis";

    // 1 MB = 1024 * 1024 bytes.
    public const long BytesPerMegabyte = 1024 * 1024;

    /// <summary>Largest accepted upload. POC value; the SRS does not set one yet.</summary>
    // Checked by Kestrel, the upload endpoint, model import and the browser.
    [Range(typeof(long), "1", "2147483647", ErrorMessage = "MaxUploadBytes must be between 1 and 2147483647 bytes.")]
    public long MaxUploadBytes { get; set; } = 50 * BytesPerMegabyte;
    // Upload limit in whole MB, for error messages.
    public long MaxUploadMegabytes => MaxUploadBytes / BytesPerMegabyte;

    /// <summary>MA_TIMEOUT from the Hazard Analysis (SR-MA-3): server processing stops after this.</summary>
    // Only applies to parsing the upload on the server, not to rendering in the browser.
    [Range(1, int.MaxValue, ErrorMessage = "TimeoutSeconds must be greater than zero.")]
    public int TimeoutSeconds { get; set; } = 120;

    /// <summary>Folder of sample STEP files loaded on every startup and refresh, relative to the content root.</summary>
    [Required(ErrorMessage = "SampleFolder must not be empty.")]
    public string SampleFolder { get; set; } = "../sample_step_files";
}
