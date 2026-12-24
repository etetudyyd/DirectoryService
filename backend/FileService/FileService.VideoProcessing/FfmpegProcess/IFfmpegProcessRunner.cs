using CSharpFunctionalExtensions;
using DirectoryService.VOs;
using Shared.SharedKernel;

namespace DirectoryService.FfmpegProcess;

public interface IFfmpegProcessRunner
{
    Task<UnitResult<Error>> GenerateHlsASync(
        string inputFileUrl,
        string outputDirectory,
        CancellationToken cancellationToken = default);
    
    Task<Result<VideoMetadata, Error>> ExtractMetadataAsync(
        string inputFileUrl,
        CancellationToken cancellationToken = default);

    Task<UnitResult<Error>> GeneratePreviewAsync(
        string inputFileUrl,
        string outputFilePath,
        CancellationToken cancellationToken = default);
}
