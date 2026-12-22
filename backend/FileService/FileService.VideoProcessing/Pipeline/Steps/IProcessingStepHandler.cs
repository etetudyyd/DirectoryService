using CSharpFunctionalExtensions;
using DirectoryService.MediaProcessing;
using Shared.SharedKernel;

namespace DirectoryService.Pipeline.Steps;

public interface IProcessingStepHandler
{
    StepType StepType { get; }
    
    Task<Result<ProcessingContext, Error>> ExecuteAsync(ProcessingContext context, CancellationToken cancellationToken = default);
}

