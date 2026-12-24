using CSharpFunctionalExtensions;
using DirectoryService.Pipeline;
using Microsoft.Extensions.Logging;
using Shared.SharedKernel;

namespace DirectoryService;

public class VideoProcessingService : IVideoProcessingService
{
    private readonly ILogger<VideoProcessingService> _logger;
    
    private readonly IProcessingPipeline _pipeline;

    public VideoProcessingService(ILogger<VideoProcessingService> logger, IProcessingPipeline pipeline)
    {
        _logger = logger;
        _pipeline = pipeline;
    }
    
    public async Task<UnitResult<Error>> ProcessVideoAsync(
        Guid videoAssetId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting processing video for VideoAssetId: {VideoAssetId}", videoAssetId);
        
        // pipeline steps
        UnitResult<Error> pipelineResult = await _pipeline.ProcessAllStepsAsync(videoAssetId, cancellationToken);
        if (pipelineResult.IsFailure)
            return pipelineResult.Error;
        
        _logger.LogInformation("Finished processing video: {VideoAssetId}", videoAssetId);

        return pipelineResult;
    }
}