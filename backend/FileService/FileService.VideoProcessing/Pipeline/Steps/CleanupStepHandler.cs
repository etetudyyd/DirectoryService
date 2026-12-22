using CSharpFunctionalExtensions;
using DirectoryService.FilesStorage;
using DirectoryService.MediaProcessing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.SharedKernel;

namespace DirectoryService.Pipeline.Steps;

public class CleanupStepHandler : IProcessingStepHandler
{
    private readonly ILogger<CleanupStepHandler> _logger;
    private readonly IFileStorageProvider _fileStorageProvider;
    private readonly FileStorageOptions _options;

    public CleanupStepHandler(
        ILogger<CleanupStepHandler> logger,
        IOptions<FileStorageOptions> options,
        IFileStorageProvider fileStorageProvider)
    {
        _logger = logger;
        _options = options.Value;
        _fileStorageProvider = fileStorageProvider;
    }
    public StepType StepType => StepType.CLEANUP;
    public async Task<Result<ProcessingContext, Error>> ExecuteAsync(
        ProcessingContext context,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Cleaning up temporary files for VideoAssetId: {VideoAssetId}",
            context.VideoAsset.Id);

        if (string.IsNullOrWhiteSpace(context.WorkingDirectory))
        {
            _logger.LogInformation("Working directory is not set");
            return await Task.FromResult(context);
        }

        Result<string, Error> deleteResult = await _fileStorageProvider.DeleteFileAsync(
            context.VideoAsset.RawKey!,
            cancellationToken);

        if(deleteResult.IsFailure)
            _logger.LogWarning("Failed to delete raw file from storage for VideoAssetId: {VideoAssetId}, Error: {Error}",
                context.VideoAsset.Id,
                deleteResult.Error);
        else
            _logger.LogDebug("Raw file deleted from storage for VideoAssetId: {VideoAssetId}", 
                context.VideoAsset.Id);

        try
        {
            if (Directory.Exists(context.WorkingDirectory))
            {
                Directory.Delete(context.WorkingDirectory, recursive: true);
                _logger.LogDebug("Working directory deleted: {WorkingDirectory}", context.WorkingDirectory);

                context.Cleanup();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to delete working directory: {WorkingDirectory}. Will be cleaned up later.",
                context.WorkingDirectory);
        }
        
        return await Task.FromResult(context);
    }
}