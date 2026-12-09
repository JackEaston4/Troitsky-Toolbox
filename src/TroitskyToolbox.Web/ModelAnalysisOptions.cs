using System.ComponentModel.DataAnnotations;

namespace TroitskyToolbox.Web;

/// <summary>Settings for the Model Analysis endpoints, bound from the "ModelAnalysis" config section.</summary>
public sealed class ModelAnalysisOptions
{
    public const string Section = "ModelAnalysis";

    public const long BytesPerMegabyte = 1024 * 1024;

    /// <summary>Largest accepted upload. POC value; the SRS does not set one yet.</summary>
    [Range(typeof(long), "1", "2147483647", ErrorMessage = "MaxUploadBytes must be between 1 and 2147483647 bytes.")]
    public long MaxUploadBytes { get; set; } = 50 * BytesPerMegabyte;
    public long MaxUploadMegabytes => MaxUploadBytes / BytesPerMegabyte;

    /// <summary>MA_TIMEOUT from the Hazard Analysis (SR-MA-3): server processing stops after this.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "TimeoutSeconds must be greater than zero.")]
    public int TimeoutSeconds { get; set; } = 120;

    /// <summary>Folder of sample STEP files used to seed the library on first run, relative to the content root.</summary>
    [Required(ErrorMessage = "SampleFolder must not be empty.")]
    public string SampleFolder { get; set; } = "../sample_step_files";

    /// <summary>Folder stored models live in (FR-KR-1), relative to the content root. M16.</summary>
    [Required(ErrorMessage = "StorageRoot must not be empty.")]
    public string StorageRoot { get; set; } = "App_Data/models";
}
