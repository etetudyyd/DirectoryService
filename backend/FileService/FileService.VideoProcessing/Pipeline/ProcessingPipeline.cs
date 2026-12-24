using CSharpFunctionalExtensions;
using DirectoryService.Assets;
using DirectoryService.Database;
using DirectoryService.MediaProcessing;
using DirectoryService.Pipeline.Steps;
using Microsoft.Extensions.Logging;
using Shared.SharedKernel;

namespace DirectoryService.Pipeline;

public class ProcessingPipeline : IProcessingPipeline
{
    private readonly IEnumerable<IProcessingStepHandler> _stepHandlers;
    
    private readonly ILogger<ProcessingPipeline> _logger;
    
    private readonly IVideoProcessingRepository  _videoProcessingRepository;
    
    private readonly IMediaAssetsRepository _mediaAssetsRepository;
    
    private readonly ITransactionManager _transactionManager;

    public ProcessingPipeline(
        IEnumerable<IProcessingStepHandler> stepHandlers,
        ITransactionManager transactionManager,
        IMediaAssetsRepository mediaAssetsRepository,
        IVideoProcessingRepository videoProcessingRepository,
        ILogger<ProcessingPipeline> logger)
    {
        _stepHandlers = stepHandlers;
        _transactionManager = transactionManager;
        _mediaAssetsRepository = mediaAssetsRepository;
        _videoProcessingRepository = videoProcessingRepository;
        _logger = logger;
    }
    
    public async Task<UnitResult<Error>> ProcessAllStepsAsync(Guid videoAssetId,
        CancellationToken cancellationToken = default)
    {
        Result<ProcessingContext, Error> contextResult = await LoadContextAsync(videoAssetId, cancellationToken);
        if (contextResult.IsFailure)
            return contextResult.Error;

        ProcessingContext context = contextResult.Value;
        
        UnitResult<Error> executionResult = await ExecuteAllStepsAsync(context, cancellationToken);
        if (executionResult.IsFailure)
            return await FinalizeWithFailureASync(context, executionResult.Error, cancellationToken);
        
        return await FinalizeAsync(context, cancellationToken);
    }

    private async Task<UnitResult<Error>> FinalizeAsync(
        ProcessingContext context,
        CancellationToken cancellationToken)
    {
        Guid videoAssetId = context.VideoAsset.Id;

        UnitResult<Error> assetCompleteResult = context.VideoAsset.CompleteProcessing();
        if (assetCompleteResult.IsFailure)
            return assetCompleteResult.Error;

        _logger.LogInformation("Processed VideoProcessing for VideoAssetID: {VideoAssetId}", videoAssetId);
        
        var saveResult = await _transactionManager.SaveChangesAsync(cancellationToken);
        if (saveResult.IsFailure)
        {
            _logger.LogError("Failed to save VideoProcessing for VideoAssetID: {VideoAssetId}", videoAssetId);
            return saveResult.Error;
        }
        
        return UnitResult.Success<Error>();
        }

    private async Task<UnitResult<Error>> FinalizeWithFailureASync(
        ProcessingContext context,
        Error error,
        CancellationToken cancellationToken)
    {
        Guid videoAssetId = context.VideoAsset.Id;

        context.VideoProcess.Fail(error.Message);
        context.VideoAsset.FailProcessing(DateTime.UtcNow);
        context.Cleanup();
        
        _logger.LogError(
            "Video processing step: {VideoAssetId} failed with error: {ErrorMessage}",
            videoAssetId,  error.Message);
        
        var saveResult = await _transactionManager.SaveChangesAsync(cancellationToken);
        if (saveResult.IsFailure)
        {
            _logger.LogError("Failed to save failure state for VideoAssetID: {VideoAssetId}", videoAssetId);
            
            return saveResult.Error;
        }

        return UnitResult.Failure(error);
    }

    private async Task<UnitResult<Error>> ExecuteAllStepsAsync(ProcessingContext context, CancellationToken cancellationToken)
    {
        Guid videoAssetId = context.VideoAsset.Id; 
        
        while (true)
        {
            var stepResult = context.VideoProcess.ProcessNextStep();

            if (stepResult.IsFailure)
            {
                _logger.LogWarning("Failed to process next step for VideoAssetID: {VideoAssetId}, Status: {Status}", videoAssetId, context.VideoProcess.Status);
                context.VideoAsset.FailProcessing(DateTime.UtcNow);
                await _transactionManager.SaveChangesAsync(cancellationToken);
                return stepResult.Error;
            }

            if (stepResult.Value is null)
            {
                _logger.LogInformation("All processing steps completed for VideoAssetID: {VideoAssetId}, Status: {Status}",  videoAssetId, context.VideoProcess.Status);
                return UnitResult.Success<Error>();
            }
            
            ProcessingStep currentStep = stepResult.Value;
            _logger.LogInformation("Processing step {StepType} (Order: {Order}) for VideoAssetID: {VideoAssetId}", currentStep.StepType, currentStep.Order, videoAssetId);
            
            IProcessingStepHandler? stepHandler = _stepHandlers.FirstOrDefault(h => h.StepType == currentStep.StepType);

            if (stepHandler is null)
            {
                string error = $"No handler found for step {currentStep.StepType}";
                _logger.LogError(error);
                
                context.VideoProcess.FailCurrentStep(error);
                context.VideoProcess.Fail(error, isCritical: true);
                context.VideoAsset.FailProcessing(DateTime.UtcNow);
                
                var saveResult = await _transactionManager.SaveChangesAsync(cancellationToken);
                if (saveResult.IsFailure)
                    _logger.LogWarning("Failed to save current processing step: {StepType}, ID: {VideoAssetId}", currentStep.StepType, videoAssetId);
                
                return Error.Failure("pipeline.handler.not.found", error);
            }
            var executionResult = await ExecuteStepSafelyAsync(stepHandler, context, cancellationToken);
            if (executionResult.IsFailure)
            {
                _logger.LogError("Failed to save current processing step: {Error}", executionResult.Error);
                context.VideoProcess.FailCurrentStep(executionResult.Error.Message);
                context.VideoProcess.Fail(executionResult.Error.Message, isCritical: true);
                context.VideoAsset.FailProcessing(DateTime.UtcNow);
                
                UnitResult<Error> saveResult = await _transactionManager.SaveChangesAsync(CancellationToken.None);
                if (saveResult.IsFailure)
                {
                    _logger.LogError("Failed to save current processing step: {StepType}, ID: {VideoAssetId}", currentStep.StepType, videoAssetId);
                }
                return executionResult.Error;
            }

            context.VideoProcess.CompleteCurrentStep();
            _logger.LogInformation("Step completed for VideoAssetId: {VideoAssetId}, Progress: {Progress}%", videoAssetId, context.VideoProcess.ProcessingPercentage);
            
            var completeSaveResult = await _transactionManager.SaveChangesAsync(CancellationToken.None);
            if (completeSaveResult.IsFailure)
            {
                _logger.LogError("Failed to save progress after step {StepType} for VideoAssetID: {VideoAssetId}", currentStep.StepType, videoAssetId);
                return completeSaveResult.Error;
            }
        }
    }

    private async Task<Result<ProcessingContext, Error>> ExecuteStepSafelyAsync(
        IProcessingStepHandler step,
        ProcessingContext context,
        CancellationToken cancellationToken)
    {
        try
        {
            return await step.ExecuteAsync(context, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing step: {Error}", ex.Message);
            
            return Error.Failure("pipeline.handler.not.found", ex.Message);
        }
    }

    private async Task<Result<ProcessingContext, Error>> LoadContextAsync(
        Guid videoAssetId, CancellationToken cancellationToken)
    {
        Result<VideoProcess, Error> processingResult = await _videoProcessingRepository
            .GetBy(vp => vp.VideoAssetId == videoAssetId, cancellationToken);

        VideoProcess videoProcess;

        if (processingResult.IsFailure)
        {
            VideoProcess newProcess = new(videoAssetId);
            videoProcess = newProcess;

            _videoProcessingRepository.Add(videoProcess);
            
            _logger.LogInformation("Created new VideoProcessing for VideoAssetID: {VideoAssetId}", videoAssetId);
        }
        else
        {
            videoProcess = processingResult.Value;
            _logger.LogInformation("Loaded existing VideoProcess for VideoAssetID: {VideoAssetId}", videoAssetId);
        }

        Result<VideoAsset, Error> assetResult = await _mediaAssetsRepository
            .GetVideoBy(a => a.Id == videoAssetId, cancellationToken);

        if(assetResult.IsFailure)
            return assetResult.Error;
        
        var startResult = assetResult.Value.StartProcessing();
        if(startResult.IsFailure)
            return startResult.Error;

        var saveChanges = await _transactionManager.SaveChangesAsync(cancellationToken);
        if(saveChanges.IsFailure)
            return saveChanges.Error;

        ProcessingContext processingContext = new ProcessingContext{
            VideoAsset = assetResult.Value,
            VideoProcess = videoProcess,
        };
        
        return processingContext;
    }
}
