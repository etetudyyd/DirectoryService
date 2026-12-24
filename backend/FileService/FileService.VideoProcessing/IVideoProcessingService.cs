using CSharpFunctionalExtensions;
using Shared.SharedKernel;

namespace DirectoryService;

public interface IVideoProcessingService
{
    Task<UnitResult<Error>> ProcessVideoAsync(
        Guid videoAssetId,
        CancellationToken cancellationToken = default);
}