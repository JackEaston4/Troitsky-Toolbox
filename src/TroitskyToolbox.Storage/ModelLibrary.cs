using System.Security.Cryptography;
using TroitskyToolbox.ModelAnalysis;

namespace TroitskyToolbox.Storage;

/// <inheritdoc cref="IModelLibrary"/>
/// <remarks>
/// Models are held in memory only; nothing survives a restart (persistence is out of scope for the POC).
/// The sample folder is imported again on every start, so the list is never empty.
/// </remarks>
public sealed class ModelLibrary(IModelImport import, string sampleFolder) : IModelLibrary
{
    private readonly Lock _lock = new();
    private readonly List<StoredModel> _models = [];

    public IReadOnlyList<StoredModel> ListModels()
    {
        lock (_lock)
        {
            return _models.OrderBy(m => m.FileName, StringComparer.OrdinalIgnoreCase).ToList();
        }
    }

    public StoredModel? GetModel(Guid id)
    {
        lock (_lock)
        {
            return _models.Find(m => m.Id == id);
        }
    }

    public async Task<UploadResult> UploadModelAsync(Stream content, string fileName, CancellationToken ct = default)
    {
        // The request body size is already capped by Kestrel (Program.cs) and checked again by ValidateAsync.
        using MemoryStream buffer = new();
        await content.CopyToAsync(buffer, ct);
        return await AddAsync(buffer.ToArray(), fileName, ct);
    }

    public async Task<RefreshResult> RefreshAsync(CancellationToken ct = default)
    {
        int added = 0;
        int alreadyStored = 0;
        List<RefreshFailure> failed = [];
        if (!Directory.Exists(sampleFolder)) return new RefreshResult(added, alreadyStored, failed);

        foreach (string path in Directory.EnumerateFiles(sampleFolder).Where(IsStepFile))
        {
            string fileName = Path.GetFileName(path);
            UploadResult result;
            try
            {
                result = await AddAsync(await File.ReadAllBytesAsync(path, ct), fileName, ct);
            }
            // Any error (unreadable file, parser crash) is reported for that file instead of stopping startup.
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                failed.Add(new RefreshFailure(fileName, ex.Message));
                continue;
            }

            switch (result)
            {
                case UploadResult.Success { AlreadyStored: true }:
                    alreadyStored++;
                    break;
                case UploadResult.Success:
                    added++;
                    break;
                case UploadResult.Failure failure:
                    failed.Add(new RefreshFailure(fileName, failure.Error.Message));
                    break;
            }
        }

        return new RefreshResult(added, alreadyStored, failed);
    }

    /// <summary>
    /// Validates the file, then stores it unless a model with the same SHA-256 is already stored.
    /// Validation runs first so an invalid file is always rejected, even if it is a duplicate.
    /// </summary>
    private async Task<UploadResult> AddAsync(byte[] content, string fileName, CancellationToken ct)
    {
        StepInspectionResult validation = await import.ValidateAsync(content, fileName, ct);
        if (validation is StepInspectionResult.Failure failure) return new UploadResult.Failure(failure.Error);

        StepInspection inspection = ((StepInspectionResult.Success)validation).Inspection;
        string sha256 = Convert.ToHexStringLower(SHA256.HashData(content));
        lock (_lock)
        {
            StoredModel? existing = _models.Find(m => m.Sha256 == sha256);
            if (existing is not null) return new UploadResult.Success(existing, AlreadyStored: true);

            StoredModel model = new(
                Guid.NewGuid(), Path.GetFileName(fileName), content, sha256, DateTimeOffset.UtcNow, inspection);
            _models.Add(model);
            return new UploadResult.Success(model, AlreadyStored: false);
        }
    }

    // Skips unrelated files (e.g. a README) so they aren't reported as failures.
    private static bool IsStepFile(string path) =>
        ModelImport.AllowedExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());
}
