using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Shared.SharedKernel;

namespace DirectoryService;

public class VideoProcessingService
{
    private readonly ILogger<VideoProcessingService> _logger;

    public VideoProcessingService(ILogger<VideoProcessingService> logger)
    {
        _logger = logger;
    }
    
    public async Task<UnitResult<Error>> ProcessVideoAsync(
        Guid videoAssetId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting processing video for VideoAssetId: {VideoAssetId}", videoAssetId);
        
        // pipeline steps
        
        
        
        /* public enum StepType
            {
                INITIALIZE,
                EXTRACT_METADATA,
                GENERATE_HLS,
                UPLOAD_HLS,
                GENERATE_PREVIEW,
                CLEANUP,
            }
        */

        return UnitResult.Success<Error>();
    }
}