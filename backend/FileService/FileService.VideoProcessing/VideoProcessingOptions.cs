namespace DirectoryService;

public sealed class VideoProcessingOptions
{
    public const string SECTION_NAME = "VideoProcessing";

    public string FfmpegPath { get; init; } 
    
    public string FfprobePath { get; init; } 
    
    public bool UseHardwareAcceleration { get; init; }

    public string VideoEncoder { get; init; } 

    public string VideoPreset { get; init; } 

    public int UploadingDegreeOfParallelism { get; init; }
    
    public int MaxRetries { get; init; } 
    
    public int RetryDelaySeconds { get; init; } 
}
