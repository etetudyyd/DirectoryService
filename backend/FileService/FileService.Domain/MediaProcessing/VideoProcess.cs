using CSharpFunctionalExtensions;
using Shared.SharedKernel;

namespace DirectoryService.MediaProcessing;

public class VideoProcess
{
    private static readonly Dictionary<StepType, int> _stepWeights = new()
    {
        { StepType.INITIALIZE, 0 },
        { StepType.EXTRACT_METADATA, 10 },
        { StepType.GENERATE_HLS, 60 },
        { StepType.UPLOAD_HLS, 15 },
        { StepType.GENERATE_PREVIEW, 10 },
        { StepType.CLEANUP, 5 },
    };

    public VideoProcess(Guid videoAssetId)
    {
        Id = Guid.NewGuid();
        VideoAssetId = videoAssetId;
        Status = ProcessingStatus.IN_PROGRESS;
        ProcessingPercentage = 0;
        CreatedAt = DateTime.UtcNow;

        InitializeSteps();
    }

    private VideoProcess() { }

    private readonly List<ProcessingStep> _steps = [];

    public Guid Id { get; private set; }

    public Guid VideoAssetId { get; private set; }

    public ProcessingStatus Status { get; private set; }

    public int ProcessingPercentage { get; private set; }

    public string? ErrorMessage { get; private set; }

    public bool IsCriticalError { get; private set; }

    public int RetryCount { get; private set; }

    public int MaxRetries { get; private set; }

    public DateTime NextRetryAt { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? CompletedAt { get; private set; }

    public IReadOnlyList<ProcessingStep> Steps => _steps.AsReadOnly();

    public ProcessingStep? CurrentStep => _steps.FirstOrDefault(s => s.Status == StepStatus.IN_PROGRESS);

    private void InitializeSteps()
    {
        int order = 1;
        foreach ((StepType stepType, int weight) in _stepWeights)
        {
            _steps.Add(new ProcessingStep(stepType, order++, weight));
        }
    }

    public Result<ProcessingStep?, Error> ProcessNextStep(ProcessingStep? step = null)
    {
        if (Status != ProcessingStatus.IN_PROGRESS)
        {
            return Error.Failure(
                "processing.invalid.status",
                $"Cannot process step {step?.Id}");
        }

        if (CurrentStep is not null)
            return Error.Failure("processing.step.in.progress", "Complete the current step before starting the next one");

        ProcessingStep? nextStep = _steps
            .OrderBy(s => s.Order)
            .FirstOrDefault(s => s.Status == StepStatus.PENDING);

        if (nextStep is null)
        {
            UnitResult<Error> completeResult = Complete();
            return completeResult.IsFailure ? completeResult.Error : Result.Success<ProcessingStep?, Error>(null);
        }

        UnitResult<Error> startResult = nextStep.Start();
        if (startResult.IsFailure)
            return startResult.Error;

        return Result.Success<ProcessingStep?, Error>(nextStep);
    }

    private UnitResult<Error> Complete()
    {
        if (Status != ProcessingStatus.IN_PROGRESS)
        {
            return Error.Validation(
                "step.error.required",
                $"Can only fail step with IN_PROGRESS status, current: {Status}");
        }

        bool allStepsCompleted = _steps.All(s => s.Status == StepStatus.COMPLETED);
        if (!allStepsCompleted)
        {
            return Error.Validation(
                "process.incomplete.steps",
                "Cannot complete processing when not all steps are completed");
        }

        Status = ProcessingStatus.COMPLETED;
        CompletedAt = DateTime.UtcNow;
        ProcessingPercentage = 100;

        return UnitResult.Success<Error>();

    }

    public UnitResult<Error> CompleteCurrentStep(string? resultData = null)
    {
        if (Status != ProcessingStatus.IN_PROGRESS)
        {
            return Error.Validation(
                "process.incomplete.status",
                $"Can only fail step with status, current: {Status}");
        }

        ProcessingStep? currentStep = CurrentStep;
        if (currentStep is null)
        {
            return Error.Validation(
                "process.no.active.step",
                "No active step to complete");
        }

        UnitResult<Error> completeResult = currentStep.Complete(resultData);

        if (completeResult.IsFailure)
            return completeResult.Error;

        RecalculateProgress();

        return UnitResult.Success<Error>();
    }

    private void RecalculateProgress()
    {
        int totalProgress = _steps
            .Where(s => s.Status == StepStatus.COMPLETED)
            .Sum(s => s.Weight);

        ProcessingPercentage = totalProgress;
    }

    public UnitResult<Error> FailCurrentStep(string errorMessage)
    {
        if (Status != ProcessingStatus.IN_PROGRESS)
        {
            return Error.Validation(
                "process.invalid.status",
                $"Can only fail step with IN_PROGRESS status, current: {Status}");
        }

        ProcessingStep? currentStep = CurrentStep;
        if (currentStep is null)
        {
            return Error.Validation(
                "process.no.active.step",
                "No active step to complete");
        }

        UnitResult<Error> failResult = currentStep.Fail(errorMessage);

        return failResult.IsFailure ? failResult.Error : UnitResult.Success<Error>();
    }

    public UnitResult<Error> Fail(string? errorMessage, bool isCritical = false)
    {
        if (Status != ProcessingStatus.IN_PROGRESS)
        {
            return Error.Validation(
                "processing.invalid.status",
                $"Can only fail step with IN_PROGRESS status, current: {Status}");
        }

        if (string.IsNullOrWhiteSpace(errorMessage))
        {
            return Error.Validation(
                "processing.error.required",
                "Error message is required");
        }

        Status = ProcessingStatus.FAILED;
        ErrorMessage = errorMessage;
        CompletedAt = DateTime.UtcNow;
        IsCriticalError = isCritical;

        return UnitResult.Success<Error>();
    }

    public bool CanRetry() => RetryCount < MaxRetries && !IsCriticalError;

    public UnitResult<Error> Reset()
    {
        if (Status != ProcessingStatus.FAILED)
        {
            return Error.Validation(
                "processing.invalid.status",
                $"Can only reset from FAILED status, current: {Status}");
        }

        Status = ProcessingStatus.IN_PROGRESS;
        CompletedAt = null;
        ErrorMessage = null;
        IsCriticalError = false;

        foreach (ProcessingStep step in _steps)
        {
            step.Reset();
        }

        return UnitResult.Success<Error>();
    }

    public UnitResult<Error> ScheduleRetry(DateTime nextRetryAt)
    {
        if (Status != ProcessingStatus.FAILED)
        {
            return Error.Validation(
                "processing.invalid.status",
                $"Can only retry from FAILED status, current: {Status}");
        }

        if (IsCriticalError)
        {
            return Error.Validation(
                "processing.retry.critical",
                $"Cannot retry critical failure, current status: {Status}");
        }

        if (RetryCount >= MaxRetries)
        {
            return Error.Validation(
                "processing.retry.exhausted",
                $"Max retries reached, current status: {Status}");
        }

        RetryCount++;
        NextRetryAt = nextRetryAt;

        return UnitResult.Success<Error>();
    }
}

public enum ProcessingStatus
{
    IN_PROGRESS,
    COMPLETED,
    FAILED,
}
