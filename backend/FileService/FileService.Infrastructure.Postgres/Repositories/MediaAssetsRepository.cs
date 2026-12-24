using System.Linq.Expressions;
using CSharpFunctionalExtensions;
using DirectoryService.Assets;
using DirectoryService.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shared.SharedKernel;

namespace DirectoryService.Repositories;

public class MediaAssetsRepository : IMediaAssetsRepository
{
    private readonly FileServiceDbContext _dbContext;
    private readonly ILogger<MediaAssetsRepository> _logger;

    public MediaAssetsRepository(FileServiceDbContext dbContext, ILogger<MediaAssetsRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public Result<Guid, Error> Add(MediaAsset mediaAsset, CancellationToken cancellationToken)
    {
        _dbContext.MediaAssets.Add(mediaAsset);
        return mediaAsset.Id;
    }

    public async Task<Result<MediaAsset, Error>> GetBy(Expression<Func<MediaAsset, bool>> predicate, CancellationToken cancellationToken = default)
    {
        MediaAsset? mediaAsset = await _dbContext.MediaAssets.FirstOrDefaultAsync(predicate, cancellationToken);

        if (mediaAsset is null)
            return GeneralErrors.General.NotFound();

        return mediaAsset;
    }

    public async Task<Result<VideoAsset, Error>> GetVideoBy(
        Expression<Func<VideoAsset, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        VideoAsset? videoAsset = await _dbContext.MediaAssets
            .OfType<VideoAsset>()
            .FirstOrDefaultAsync(predicate, cancellationToken);

        if (videoAsset is null)
            return GeneralErrors.General.NotFound();

        return videoAsset;
    }


    public async Task<UnitResult<Error>> RemoveAsync(MediaAsset mediaAsset, CancellationToken cancellationToken = default)
    {
        try
        {
            _dbContext.MediaAssets.Remove(mediaAsset);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError("Failed to remove mediaAsset. {ex}", ex);
            return GeneralErrors.General.ValueIsInvalid();
        }

        return UnitResult.Success<Error>();
    }
}