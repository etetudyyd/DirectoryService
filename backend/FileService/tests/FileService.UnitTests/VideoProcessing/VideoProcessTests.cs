using DirectoryService.MediaProcessing;

namespace DirectoryService.VideoProcessing;

public sealed class VideoProcessTests
{
    [Fact]
    public void CreateVideoProcess_Should_Initialize_OrderedPendingSteps()
    {
        // Arrange
        Guid videoAssetId = Guid.NewGuid();

        // Act
        var process = new VideoProcess(videoAssetId);

        // Assert
        Assert.Equal(ProcessingStatus.IN_PROGRESS, process.Status);
        Assert.Equal(0, process.ProcessingPercentage);
        Assert.Null(process.CurrentStep);
        Assert.Equal(
            [
                StepType.INITIALIZE, StepType.EXTRACT_METADATA, StepType.GENERATE_HLS,
                StepType.UPLOAD_HLS, StepType.GENERATE_PREVIEW, StepType.CLEANUP
            ],
            process.Steps.Select(step => step.StepType));
        Assert.All(process.Steps, step => Assert.Equal(StepStatus.PENDING, step.Status));
        Assert.Equal(100, process.Steps.Sum(step => step.Weight));
    }

    [Fact]
    public void ProcessVideo_Should_CompleteStepsInOrder_AndReach100Percent()
    {
        // Arrange
        var process = new VideoProcess(Guid.NewGuid());

        // Act
        foreach (ProcessingStep expectedStep in process.Steps)
        {
            var startResult = process.ProcessNextStep();

            Assert.True(startResult.IsSuccess);
            Assert.Same(expectedStep, startResult.Value);
            Assert.Same(expectedStep, process.CurrentStep);
            Assert.True(process.CompleteCurrentStep($"completed {expectedStep.StepType}").IsSuccess);
        }

        // Assert
        Assert.Equal(100, process.ProcessingPercentage);
        Assert.Null(process.CurrentStep);

        var completionResult = process.ProcessNextStep();

        Assert.True(completionResult.IsSuccess);
        Assert.Null(completionResult.Value);
        Assert.Equal(ProcessingStatus.COMPLETED, process.Status);
        Assert.Equal(100, process.ProcessingPercentage);
        Assert.NotNull(process.CompletedAt);
    }

    [Fact]
    public void ProcessNextStep_Should_Fail_WhenCurrentStepIsActive()
    {
        // Arrange
        var process = new VideoProcess(Guid.NewGuid());
        Assert.True(process.ProcessNextStep().IsSuccess);

        // Act
        var result = process.ProcessNextStep();

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(StepType.INITIALIZE, process.CurrentStep?.StepType);
    }

    [Fact]
    public void Reset_Should_RestoreSteps_AfterProcessFailure()
    {
        // Arrange
        var process = new VideoProcess(Guid.NewGuid());
        Assert.True(process.ProcessNextStep().IsSuccess);
        Assert.True(process.FailCurrentStep("ffmpeg failed").IsSuccess);
        Assert.True(process.Fail("processing failed").IsSuccess);

        Assert.Equal(StepStatus.FAILED, process.Steps[0].Status);
        Assert.Equal("ffmpeg failed", process.Steps[0].ErrorMessage);
        Assert.Equal(ProcessingStatus.FAILED, process.Status);
        Assert.Equal("processing failed", process.ErrorMessage);

        // Act
        var result = process.Reset();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(ProcessingStatus.IN_PROGRESS, process.Status);
        Assert.Null(process.CompletedAt);
        Assert.Null(process.ErrorMessage);
        Assert.All(process.Steps, step => Assert.Equal(StepStatus.PENDING, step.Status));
        Assert.True(process.ProcessNextStep().IsSuccess);
    }

    [Fact]
    public void ScheduleRetry_Should_Fail_ForCriticalError()
    {
        // Arrange
        var process = new VideoProcess(Guid.NewGuid());
        Assert.True(process.Fail("unsupported codec", isCritical: true).IsSuccess);

        // Act
        var result = process.ScheduleRetry(DateTime.UtcNow.AddMinutes(1));

        // Assert
        Assert.False(process.CanRetry());
        Assert.True(result.IsFailure);
    }
}
