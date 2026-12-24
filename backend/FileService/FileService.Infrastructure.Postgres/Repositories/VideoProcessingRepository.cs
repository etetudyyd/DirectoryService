using System.Linq.Expressions;
using CSharpFunctionalExtensions;
using DirectoryService.Database;
using DirectoryService.MediaProcessing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shared.SharedKernel;

namespace DirectoryService.Repositories;

public class VideoProcessingRepository : IVideoProcessingRepository
{
    private readonly FileServiceDbContext _dbContext;
    private readonly ILogger<VideoProcessingRepository> _logger;

    public VideoProcessingRepository(FileServiceDbContext dbContext, ILogger<VideoProcessingRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public Result<Guid, Error> Add(VideoProcess videoProcessing)
    {
        _dbContext.VideoProcesses.Add(videoProcessing);

        return videoProcessing.Id;
    }

    public async Task<Result<VideoProcess, Error>> GetBy(
        Expression<Func<VideoProcess, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        var videoProcess = await _dbContext.VideoProcesses.FirstOrDefaultAsync(predicate, cancellationToken);

        if (videoProcess is null)
            return GeneralErrors.General.NotFound();

        return videoProcess;
    }
}