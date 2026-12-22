using Core.Abstractions;
using Core.Validation;
using CSharpFunctionalExtensions;
using DirectoryService.Assets;
using DirectoryService.Database;
using DirectoryService.FilesStorage;
using DirectoryService.Requests;
using DirectoryService.Types;
using DirectoryService.VOs;
using FluentValidation;
using Framework.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Shared.SharedKernel;

namespace DirectoryService.Features.Commands.Upload;

public sealed class UploadFileEndpoint : IEndpoint
{
     public void MapEndpoint(IEndpointRouteBuilder app)
     {
         app.MapPost("/files/upload", async Task<EndpointResult<Guid>>(
             [FromForm] UploadFileRequest request,
             [FromServices] UploadFileHandler handler,
             CancellationToken cancellationToken) =>
         {
             var command = new UploadFileCommand(request);
             return await handler.Handle(command, cancellationToken);
         }).DisableAntiforgery();
     }
}

public class UploadFileHandler : ICommandHandler<Guid, UploadFileCommand>
{
    private readonly IMediaAssetsRepository _mediaAssetRepository;
    private readonly IFileStorageProvider _fileStorageProvider;
    private readonly IValidator<UploadFileCommand> _validator;
    private readonly ILogger<UploadFileHandler> _logger;
    private readonly ITransactionManager _transactionManager;

    public UploadFileHandler(
        IMediaAssetsRepository mediaAssetRepository,
        IFileStorageProvider fileStorageProvider,
        IValidator<UploadFileCommand> validator,
        ILogger<UploadFileHandler> logger, 
        ITransactionManager transactionManager)
    {
        _mediaAssetRepository = mediaAssetRepository;
        _fileStorageProvider = fileStorageProvider;
        _validator = validator;
        _logger = logger;
        _transactionManager = transactionManager;
    }

    public async Task<Result<Guid, Errors>> Handle(
        UploadFileCommand command,
        CancellationToken cancellationToken)
    {
        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            _logger.LogInformation("Invalid request: {command}", command);
            return validationResult.ToErrors();
        }

        var request = command.Request;

        var mediaDataResult = MediaData.Create(
            FileName.Create(request.FormFile.FileName).Value,
            ContentType.Create(request.FormFile.ContentType).Value,
            request.FormFile.Length,
            1);

        if (mediaDataResult.IsFailure)
            return mediaDataResult.Error.ToErrors();

        var mediaData = mediaDataResult.Value;
        var owner = MediaOwner.Create(request.Context, request.ContextId);

        var mediaAssetResult = MediaAsset.CreateForUpload(mediaData, request.AssetType.ToAssetType(), owner.Value);

        if (mediaAssetResult.IsFailure)
        {
            _logger.LogInformation("Failed to create file {fileName}", request.FormFile.Name);
            return mediaAssetResult.Error.ToErrors();
        }

        var mediaAsset = mediaAssetResult.Value;
        var addResult = _mediaAssetRepository.Add(mediaAsset, cancellationToken);
        if (addResult.IsFailure)
        {
            _logger.LogInformation("Failed to upload file {fileName}", request.FormFile.Name);
            return addResult.Error.ToErrors();
        }

        var uploadResult = await _fileStorageProvider.UploadFileAsync(
            mediaAsset.RawKey!,
            request.FormFile.OpenReadStream(),
            mediaData.ContentType.Value,
            cancellationToken);
        if (uploadResult.IsFailure)
        {
            mediaAsset.MarkFailed(DateTime.UtcNow);
            await _transactionManager.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Failed to upload file {fileName}", request.FormFile.Name);
            return uploadResult.Error.ToErrors();
        }

        mediaAsset.MarkUploaded(DateTime.UtcNow);

        await _transactionManager.SaveChangesAsync(cancellationToken);

        _logger.LogInformation($"Uploaded file {request.FormFile.Name}");

        return addResult.Value;
    }
}