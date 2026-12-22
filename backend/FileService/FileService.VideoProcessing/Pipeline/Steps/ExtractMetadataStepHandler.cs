using CSharpFunctionalExtensions;
using DirectoryService.FfmpegProcess;
using DirectoryService.FilesStorage;
using DirectoryService.MediaProcessing;
using DirectoryService.Models;
using DirectoryService.VOs;
using Microsoft.Extensions.Logging;
using Shared.SharedKernel;

namespace DirectoryService.Pipeline.Steps;

public class ExtractMetadataStepHandler : IProcessingStepHandler
{
    public StepType StepType => StepType.EXTRACT_METADATA;

    private readonly ILogger<ExtractMetadataStepHandler> _logger;
    
    private readonly IFfmpegProcessRunner _ffmpegProcessRunner;
    
    private readonly IFileStorageProvider _fileStorageProvider;
    
    public ExtractMetadataStepHandler(
        ILogger<ExtractMetadataStepHandler> logger,
        IFfmpegProcessRunner ffmpegProcessRunner,
        IFileStorageProvider fileStorageProvider)
    {
        _logger = logger;
        _ffmpegProcessRunner = ffmpegProcessRunner;
        _fileStorageProvider = fileStorageProvider;
    }
    public async Task<Result<ProcessingContext, Error>> ExecuteAsync(
        ProcessingContext context,
        CancellationToken cancellationToken = default)
    { 
        _logger.LogInformation("Extracting metadata for VideoAssetId: {VideoAssetId}",
            context.VideoAsset.Id);

        Result<MediaUrl, Error> inputFileUrl = await _fileStorageProvider.GetDownloadUrlAsync(
            context.VideoAsset.UploadKey);

        if (inputFileUrl.IsFailure)
            return inputFileUrl.Error;
       
        context.SetMediaAssetUrl(inputFileUrl.Value.PresignedUrl);
       
        var metadataResult = await _ffmpegProcessRunner.ExtractMetadataAsync(
            inputFileUrl.Value.PresignedUrl,
            cancellationToken);

        if (metadataResult.IsFailure)
            return metadataResult.Error;
       
        context.VideoAsset.SetMetaData(metadataResult.Value);

        return context;
    }
}