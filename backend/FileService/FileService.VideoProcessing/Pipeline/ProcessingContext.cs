using CSharpFunctionalExtensions;
using DirectoryService.Assets;
using DirectoryService.MediaProcessing;
using Shared.SharedKernel;

namespace DirectoryService.Pipeline;

public sealed class ProcessingContext
{
    public required VideoProcess VideoProcess { get; init; }
    
    public required VideoAsset VideoAsset { get; init; }
    
    public string? WorkingDirectory { get; init; }
    
    public string? HlsOutputDirectory { get; init; }
    
    public string? MediaAssetUrl { get; init; }
}