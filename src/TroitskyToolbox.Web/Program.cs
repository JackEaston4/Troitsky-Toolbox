using TroitskyToolbox.ModelAnalysis;
using TroitskyToolbox.Storage;
using TroitskyToolbox.Web;
using TroitskyToolbox.Web.Components;
using TroitskyToolbox.Web.Endpoints;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddCircuitOptions(o => o.JSInteropDefaultCallTimeout = TimeSpan.FromMinutes(3));

IConfigurationSection modelSection = builder.Configuration.GetSection(ModelAnalysisOptions.Section);
builder.Services.AddOptions<ModelAnalysisOptions>()
    .Bind(modelSection)
    .ValidateDataAnnotations()
    .ValidateOnStart();
ModelAnalysisOptions modelOptions = modelSection.Get<ModelAnalysisOptions>() ?? new ModelAnalysisOptions();
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = checked(modelOptions.MaxUploadBytes + 1024));

// M18 STEP parsing, M7 model import validation (FR-MA-1, NFR-MA-1).
builder.Services.AddSingleton<IStepParser, StepParserService>();
builder.Services.AddSingleton<IModelImport>(sp =>
{
    ModelAnalysisOptions opts = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<ModelAnalysisOptions>>().Value;
    return new ModelImport(
        sp.GetRequiredService<IStepParser>(),
        opts.MaxUploadBytes,
        TimeSpan.FromSeconds(opts.TimeoutSeconds));
});

// M8 model library, in memory only for the POC (FR-KR-1, FR-KR-2).
builder.Services.AddSingleton<IModelLibrary>(sp =>
{
    IWebHostEnvironment env = sp.GetRequiredService<IWebHostEnvironment>();
    ModelAnalysisOptions opts = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<ModelAnalysisOptions>>().Value;
    string sampleFolder = Path.GetFullPath(Path.Combine(env.ContentRootPath, opts.SampleFolder));
    return new ModelLibrary(sp.GetRequiredService<IModelImport>(), sampleFolder);
});

WebApplication app = builder.Build();

// Fill the library from the sample folder, since nothing is kept between runs.
RefreshResult startupRefresh = await app.Services.GetRequiredService<IModelLibrary>().RefreshAsync();
ILogger<Program> startupLogger = app.Services.GetRequiredService<ILogger<Program>>();
startupLogger.SampleSyncCompleted(startupRefresh.Added, startupRefresh.AlreadyStored, startupRefresh.Failed.Count);
foreach (RefreshFailure failure in startupRefresh.Failed)
{
    startupLogger.SampleImportFailed(failure.FileName, failure.Message);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapModelEndpoints();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

/// <summary>Startup log messages, source-generated with [LoggerMessage] (required by CA1848/CA1873).</summary>
internal static partial class StartupLog
{
    [LoggerMessage(Level = LogLevel.Information,
        Message = "Sample folder sync at startup: added {Added}, already stored {AlreadyStored}, failed {FailedCount}")]
    public static partial void SampleSyncCompleted(this ILogger logger, int added, int alreadyStored, int failedCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sample file '{FileName}' failed to import: {Message}")]
    public static partial void SampleImportFailed(this ILogger logger, string fileName, string message);
}
