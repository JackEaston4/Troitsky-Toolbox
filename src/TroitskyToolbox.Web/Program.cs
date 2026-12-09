// App startup: registers services, loads the sample models, sets up the pipeline, runs the server.
using TroitskyToolbox.ModelAnalysis;
using TroitskyToolbox.Storage;
using TroitskyToolbox.Web;
using TroitskyToolbox.Web.Components;
using TroitskyToolbox.Web.Endpoints;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Blazor server mode. JS calls get 3 minutes so large models have time to load in the viewer.
builder.Services.AddRazorComponents().AddInteractiveServerComponents().AddCircuitOptions(o => o.JSInteropDefaultCallTimeout = TimeSpan.FromMinutes(3));

// Read the "ModelAnalysis" settings and check them at startup; bad values stop the app.
IConfigurationSection modelSection = builder.Configuration.GetSection(ModelAnalysisOptions.Section);

builder.Services.AddOptions<ModelAnalysisOptions>() .Bind(modelSection).ValidateDataAnnotations().ValidateOnStart();
// Kestrel's body limit is the upload limit plus 1 KB, so our own "too large" error is sent first.
ModelAnalysisOptions modelOptions = modelSection.Get<ModelAnalysisOptions>() ?? new ModelAnalysisOptions();
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = checked(modelOptions.MaxUploadBytes + 1024));

// M18 STEP parsing, M7 model import validation (FR-MA-1, NFR-MA-1).
// ModelImport is built by hand because it needs the size limit and timeout.
builder.Services.AddSingleton<IStepParser, StepParserService>();
builder.Services.AddSingleton<IModelImport>(sp =>
{
    ModelAnalysisOptions opts = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<ModelAnalysisOptions>>().Value;
    return new ModelImport(
        sp.GetRequiredService<IStepParser>(),
        opts.MaxUploadBytes,
        TimeSpan.FromSeconds(opts.TimeoutSeconds));
});

// M8 model library, in memory only for the POC (FR-KR-1, FR-KR-2, FR-MA-4 partial).
// The sample folder path is relative to the TroitskyToolbox.Web folder.
builder.Services.AddSingleton<IModelLibrary>(sp =>
{
    IWebHostEnvironment env = sp.GetRequiredService<IWebHostEnvironment>();
    ModelAnalysisOptions opts = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<ModelAnalysisOptions>>().Value;
    string sampleFolder = Path.GetFullPath(Path.Combine(env.ContentRootPath, opts.SampleFolder));
    return new ModelLibrary(sp.GetRequiredService<IModelImport>(), sampleFolder);
});

WebApplication app = builder.Build();

// Nothing is saved between runs, so load the sample folder on every startup (FR-MA-4 partial).
RefreshResult startupRefresh = await app.Services.GetRequiredService<IModelLibrary>().RefreshAsync();
ILogger<Program> startupLogger = app.Services.GetRequiredService<ILogger<Program>>();

startupLogger.SampleSyncCompleted(startupRefresh.Added, startupRefresh.AlreadyStored, startupRefresh.Failed.Count);

foreach (RefreshFailure failure in startupRefresh.Failed)
{
    startupLogger.SampleImportFailed(failure.FileName, failure.Message);
}

// Request pipeline (runs in the order added). Outside Development, errors show the /Error page.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
// Empty error responses show the /not-found page (this includes /api routes).
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

// Antiforgery for Blazor forms; the upload endpoint isn't a form, so it isn't affected.
app.UseAntiforgery();

// Static files (wwwroot), the /api routes (ModelEndpoints), and the Blazor app.
app.MapStaticAssets();
app.MapModelEndpoints();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

// Startup log messages. [LoggerMessage] is required by the CA1848/CA1873 lint rules.
internal static partial class StartupLog
{
    [LoggerMessage(Level = LogLevel.Information,
        Message = "Sample folder sync at startup: added {Added}, already stored {AlreadyStored}, failed {FailedCount}")]
    public static partial void SampleSyncCompleted(this ILogger logger, int added, int alreadyStored, int failedCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sample file '{FileName}' failed to import: {Message}")]
    public static partial void SampleImportFailed(this ILogger logger, string fileName, string message);
}
