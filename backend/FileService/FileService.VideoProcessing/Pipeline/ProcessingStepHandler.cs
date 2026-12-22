using CSharpFunctionalExtensions;
using DirectoryService.MediaProcessing;
using DirectoryService.Pipeline.Steps;
using Shared.SharedKernel;

namespace DirectoryService.Pipeline;

public sealed class ProcessingStepHandler : IProcessingStepHandler
{
    private readonly Func<ProcessingContext, CancellationToken, Task<Result<ProcessingContext, Error>>> _execute;

    public ProcessingStepHandler(
        StepType stepType,
        Func<ProcessingContext, CancellationToken, Task<Result<ProcessingContext, Error>>> execute)
    {
        ArgumentNullException.ThrowIfNull(execute);

        StepType = stepType;
        _execute = execute;
    }

    public StepType StepType { get; }

    public async Task<Result<ProcessingContext, Error>> ExecuteAsync(
        ProcessingContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();

        return await _execute(context, cancellationToken);
    }
}
