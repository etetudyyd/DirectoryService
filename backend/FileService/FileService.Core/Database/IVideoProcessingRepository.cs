using System.Linq.Expressions;
using CSharpFunctionalExtensions;
using DirectoryService.MediaProcessing;
using Shared.SharedKernel;

namespace DirectoryService.Database;

public interface IVideoProcessingRepository
{
    Result<Guid, Error> Add(VideoProcess videoProcessing);

    Task<Result<VideoProcess, Error>> GetBy(Expression<Func<VideoProcess, bool>> predicate, CancellationToken cancellationToken = default);
}