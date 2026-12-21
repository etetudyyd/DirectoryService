using CSharpFunctionalExtensions;
using DirectoryService.Assets;
using DirectoryService.MediaProcessing;
using Shared.SharedKernel;

namespace DirectoryService.Pipeline;

public sealed class ProcessingContext
{
    public required VideoProcess VideoProcess { get; init; }
    
    public required VideoAsset VideoAsset { get; init; }
    
    public string? WorkingDirectory { get; private set; }
    
    public string? HlsOutputDirectory { get; private set; }
    
    public string? MediaAssetUrl { get; private set; }
}