using CSharpFunctionalExtensions;
using DirectoryService.Assets;
using DirectoryService.Database;
using DirectoryService.FfmpegProcess;
using DirectoryService.FilesStorage;
using DirectoryService.MediaProcessing;
using DirectoryService.Models;
using DirectoryService.VOs;
using Microsoft.Extensions.Logging;
using Shared.SharedKernel;

namespace DirectoryService.Pipeline.Steps;

public class GeneratePreviewStepHandler : IProcessingStepHandler
{
    public StepType StepType => StepType.GENERATE_PREVIEW;

    private readonly ILogger<GeneratePreviewStepHandler> _logger;
    private readonly IFfmpegProcessRunner _ffmpegProcessRunner;
    private readonly IFileStorageProvider _fileStorageProvider;
    private readonly IMediaAssetsRepository _mediaAssetsRepository;

    public GeneratePreviewStepHandler(
        ILogger<GeneratePreviewStepHandler> logger,
        IFfmpegProcessRunner ffmpegProcessRunner,
        IFileStorageProvider fileStorageProvider,
        IMediaAssetsRepository mediaAssetsRepository)
    {
        _logger = logger;
        _ffmpegProcessRunner = ffmpegProcessRunner;
        _fileStorageProvider = fileStorageProvider;
        _mediaAssetsRepository = mediaAssetsRepository;
    }

    public async Task<Result<ProcessingContext, Error>> ExecuteAsync(
        ProcessingContext context,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Generating preview for VideoAssetId: {VideoAssetId}", context.VideoAsset.Id);

        string inputFileUrl;
        if (!string.IsNullOrWhiteSpace(context.MediaAssetUrl))
        {
            inputFileUrl = context.MediaAssetUrl;
        }
        else
        {
            Result<MediaUrl, Error> urlResult = await _fileStorageProvider.GetDownloadUrlAsync(context.VideoAsset.UploadKey);
            if (urlResult.IsFailure)
                return urlResult.Error;

            inputFileUrl = urlResult.Value.PresignedUrl;
        }

        if (string.IsNullOrWhiteSpace(context.WorkingDirectory))
        {
            UnitResult<Error> directoryResult = context.CreateWorkingDirectory();
            if (directoryResult.IsFailure)
                return directoryResult.Error;
        }

        string previewPath = Path.Combine(context.WorkingDirectory!, $"{Guid.NewGuid():N}.jpg");
        UnitResult<Error> generationResult = await _ffmpegProcessRunner.GeneratePreviewAsync(
            inputFileUrl,
            previewPath,
            cancellationToken);
        if (generationResult.IsFailure)
            return generationResult.Error;

        var previewFile = new FileInfo(previewPath);
        if (!previewFile.Exists || previewFile.Length == 0)
            return Error.Failure("preview.generation.failed", "FFmpeg did not produce a preview image");

        Result<FileName, Error> fileNameResult = FileName.Create("preview.jpg");
        Result<ContentType, Error> contentTypeResult = ContentType.Create("image/jpeg");
        if (fileNameResult.IsFailure)
            return fileNameResult.Error;
        if (contentTypeResult.IsFailure)
            return contentTypeResult.Error;

        Result<MediaData, Error> mediaDataResult = MediaData.Create(
            fileNameResult.Value,
            contentTypeResult.Value,
            previewFile.Length,
            1);
        if (mediaDataResult.IsFailure)
            return mediaDataResult.Error;

        Result<MediaOwner, Error> ownerResult = MediaOwner.Create(
            context.VideoAsset.Owner.Context,
            context.VideoAsset.Owner.EntityId);
        if (ownerResult.IsFailure)
            return ownerResult.Error;

        Result<PreviewAsset, Error> previewResult = PreviewAsset.CreateForUpload(
            Guid.NewGuid(),
            mediaDataResult.Value,
            ownerResult.Value);
        if (previewResult.IsFailure)
            return previewResult.Error;

        PreviewAsset preview = previewResult.Value;
        await using (FileStream stream = File.OpenRead(previewPath))
        {
            UnitResult<Error> uploadResult = await _fileStorageProvider.UploadFileAsync(
                preview.RawKey!,
                stream,
                contentTypeResult.Value.Value,
                cancellationToken);
            if (uploadResult.IsFailure)
                return uploadResult.Error;
        }

        UnitResult<Error> completeResult = preview.CompleteUpload(DateTime.UtcNow);
        if (completeResult.IsFailure)
            return completeResult.Error;

        UnitResult<Error> linkResult = context.VideoAsset.SetPreviewAssetId(preview.Id);
        if (linkResult.IsFailure)
            return linkResult.Error;

        Result<Guid, Error> addResult = _mediaAssetsRepository.Add(preview, cancellationToken);
        if (addResult.IsFailure)
            return addResult.Error;

        _logger.LogInformation("Generated preview {PreviewAssetId} for VideoAssetId: {VideoAssetId}",
            preview.Id, context.VideoAsset.Id);
        return context;
    }
}
