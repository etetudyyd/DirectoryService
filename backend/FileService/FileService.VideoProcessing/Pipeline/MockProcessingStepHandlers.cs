using CSharpFunctionalExtensions;
using DirectoryService.MediaProcessing;
using DirectoryService.Pipeline.Steps;
using Shared.SharedKernel;

namespace DirectoryService.Pipeline;

public static class MockProcessingStepHandlers
{
    public static IReadOnlyList<IProcessingStepHandler> CreateAll() =>
    [
        new ProcessingStepHandler(StepType.INITIALIZE, ExecuteAsync),
        new ProcessingStepHandler(StepType.EXTRACT_METADATA, ExecuteAsync),
        new ProcessingStepHandler(StepType.GENERATE_HLS, ExecuteAsync),
        new ProcessingStepHandler(StepType.UPLOAD_HLS, ExecuteAsync),
        new ProcessingStepHandler(StepType.GENERATE_PREVIEW, ExecuteAsync),
        new ProcessingStepHandler(StepType.CLEANUP, ExecuteAsync),
    ];

    private static Task<Result<ProcessingContext, Error>> ExecuteAsync(
        ProcessingContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(Result.Success<ProcessingContext, Error>(context));
    }
}
