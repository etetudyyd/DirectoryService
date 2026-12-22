using CSharpFunctionalExtensions;
using DirectoryService.FfmpegProcess;
using DirectoryService.FilesStorage;
using DirectoryService.MediaProcessing;
using DirectoryService.Models;
using Microsoft.Extensions.Logging;
using Shared.SharedKernel;

namespace DirectoryService.Pipeline.Steps;

public class GenerateHlsStepHandler : IProcessingStepHandler
{
    private readonly ILogger<ExtractMetadataStepHandler> _logger;
    
    private readonly IFfmpegProcessRunner _ffmpegProcessRunner;
    
    private readonly IFileStorageProvider _fileStorageProvider;
    
    public GenerateHlsStepHandler(
        ILogger<ExtractMetadataStepHandler> logger,
        IFfmpegProcessRunner ffmpegProcessRunner,
        IFileStorageProvider fileStorageProvider)
    {
        _logger = logger;
        _ffmpegProcessRunner = ffmpegProcessRunner;
        _fileStorageProvider = fileStorageProvider;
    }
    
    public StepType StepType => StepType.GENERATE_HLS;
    public async Task<Result<ProcessingContext, Error>> ExecuteAsync(
        ProcessingContext context,
        CancellationToken cancellationToken = default)
    { 
        _logger.LogInformation("Generating HLS for VideoAssetId: {VideoAssetId}",
            context.VideoAsset.Id);

        string inputFileUrl;

        if (!string.IsNullOrEmpty(context.MediaAssetUrl))
            inputFileUrl = context.MediaAssetUrl;
        else
        {
            _logger.LogDebug("InputFileUrl not cached, generating new presigned URL");

            var urlResult = await _fileStorageProvider.GetDownloadUrlAsync(
                context.VideoAsset.RawKey!);
            if (urlResult.IsFailure)
                return urlResult.Error;

            inputFileUrl = urlResult.Value.PresignedUrl;
        }

        if (string.IsNullOrWhiteSpace(context.HlsOutputDirectory))
        {
            return FileErrors.HlsProcessingFailed();
        }

        if (context.VideoAsset.MetaData is null)
        {
            _logger.LogDebug("Metadata is null, progress tracking will be disabled");
        }

        UnitResult<Error> result = await _ffmpegProcessRunner.GenerateHlsASync(
            inputFileUrl, context.HlsOutputDirectory!, cancellationToken);
        if(result.IsFailure)
            return result.Error;

        return context;
    }
}