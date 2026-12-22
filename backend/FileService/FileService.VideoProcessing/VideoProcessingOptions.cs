namespace DirectoryService;

public sealed class VideoProcessingOptions
{
    public const string SECTION_NAME = "VideoProcessing";

    public string FfmpegPath { get; init; } = "D:\\ffmpeg\\ffmpeg-master-latest-win64-lgpl\\bin\\ffmpeg.exe";
    
    public string FfprobePath { get; init; } = "D:\\ffmpeg\\ffmpeg-master-latest-win64-lgpl\\bin\\ffprobe.exe";
    
    public bool UseHardwareAcceleration { get; init; }

    public string VideoEncoder { get; init; } = "libx264";

    public string VideoPreset { get; init; } = "medium";

    public int UploadingDegreeOfParallelism { get; init; } = 10;
    
    public int MaxRetries { get; init; } = 3;
    
    public int RetryDelaySeconds { get; init; } = 3;
}