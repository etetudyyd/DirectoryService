using CSharpFunctionalExtensions;
using Shared.SharedKernel;

namespace DirectoryService.Pipeline;

public interface IProcessingPipeline
{
    Task<UnitResult<Error>> ProcessAllStepsAsync(Guid videoAssetId, CancellationToken cancellationToken = default);
}