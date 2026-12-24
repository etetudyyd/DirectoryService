using Core.Abstractions;
using CSharpFunctionalExtensions;
using DirectoryService.Database;
using DirectoryService.FilesStorage;
using Framework.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using Shared.SharedKernel;

namespace DirectoryService.Features.Commands.Delete;

public class DeleteFileEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/files/delete/{id:guid}", async Task<EndpointResult<Guid>>(
            [FromRoute] Guid id,
            [FromServices] DeleteFileHandler handler,
            CancellationToken cancellationToken) =>
        {
            var command = new DeleteFileCommand(id);
            return await handler.Handle(command, cancellationToken);
        }).DisableAntiforgery();
    }
}

public class DeleteFileHandler : ICommandHandler<Guid, DeleteFileCommand>
{
    private readonly IMediaAssetsRepository _mediaAssetRepository;
    private readonly IFileStorageProvider _fileStorageProvider;
    private readonly HybridCache _cache;
    private readonly ILogger<DeleteFileHandler> _logger;
    private readonly ITransactionManager _transactionManager;

    public DeleteFileHandler(
        IMediaAssetsRepository mediaAssetRepository,
        IFileStorageProvider fileStorageProvider,
        HybridCache cache,
        ILogger<DeleteFileHandler> logger, ITransactionManager transactionManager)
    {
        _mediaAssetRepository = mediaAssetRepository;
        _fileStorageProvider = fileStorageProvider;
        _cache = cache;
        _logger = logger;
        _transactionManager = transactionManager;
    }

    public async Task<Result<Guid, Errors>> Handle(
        DeleteFileCommand command,
        CancellationToken cancellationToken)
    {
        var mediaAssetResult = await _mediaAssetRepository.GetBy(
            x => x.Id == command.FileId,
            cancellationToken);

        if (mediaAssetResult.IsFailure)
        {
            _logger.LogInformation("Can`t find file to delete: {command.FileId}", command.FileId);
            return mediaAssetResult.Error.ToErrors();
        }

        var mediaAsset = mediaAssetResult.Value;

        var deleteFileResult = await _fileStorageProvider.DeleteFileAsync(mediaAsset.RawKey, cancellationToken);

        if (deleteFileResult.IsFailure)
        {
            _logger.LogInformation("Failed to delete file: {command.FileId}", command.FileId);
            return deleteFileResult.Error.ToErrors();
        }

        mediaAsset.MarkDeleted(DateTime.UtcNow);

        await _transactionManager.SaveChangesAsync(cancellationToken);
        await _cache.RemoveAsync(mediaAsset.RawKey.Value, cancellationToken);

        _logger.LogInformation($"Deleted file {command.FileId}");

        return mediaAsset.Id;
    }
}
