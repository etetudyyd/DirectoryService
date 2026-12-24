using CSharpFunctionalExtensions;
using DirectoryService.Assets;
using DirectoryService.Infrastructure;
using DirectoryService.MediaProcessing;
using Microsoft.EntityFrameworkCore;
using Shared.SharedKernel;

namespace DirectoryService.Features;

public class VideoProcessingTests : FileServiceBaseClass
{
    public VideoProcessingTests(FileServiceTestsWebFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task ProcessVideoAsync_WhenValidVideoUploaded_ShouldCompleteProcessingSuccessfully()
    {
        // arrange
        CancellationToken cancellationToken = CancellationToken.None;
        FileInfo fileInfo = new(Path.Combine(AppContext.BaseDirectory, "Resources", Constants.TESTFILE_VIDEO));
        MediaAsset uploadedAsset = await CreateVideoAssetAsync(fileInfo, cancellationToken);

        // act
        UnitResult<Error> result = await ExecuteHandler<IVideoProcessingService, UnitResult<Error>>(
            service => service.ProcessVideoAsync(uploadedAsset.Id, cancellationToken));

        // assert
        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.ToString() : null);

        await ExecuteInDb(async db =>
        {
            VideoAsset? videoAsset = await db.MediaAssets
                .OfType<VideoAsset>()
                .SingleOrDefaultAsync(asset => asset.Id == uploadedAsset.Id, cancellationToken);
            VideoProcess? videoProcess = await db.VideoProcesses
                .Include(process => process.Steps)
                .SingleOrDefaultAsync(process => process.VideoAssetId == uploadedAsset.Id, cancellationToken);

            Assert.NotNull(videoAsset);
            Assert.Equal(MediaStatus.READY, videoAsset.Status);
            Assert.NotNull(videoAsset.PreviewAssetId);

            Assert.NotNull(videoProcess);
            Assert.Equal(ProcessingStatus.COMPLETED, videoProcess.Status);
            Assert.Equal(100, videoProcess.ProcessingPercentage);
            Assert.All(videoProcess.Steps, step => Assert.Equal(StepStatus.COMPLETED, step.Status));

            PreviewAsset? previewAsset = await db.MediaAssets
                .OfType<PreviewAsset>()
                .SingleOrDefaultAsync(asset => asset.Id == videoAsset.PreviewAssetId, cancellationToken);
            Assert.NotNull(previewAsset);
            Assert.Equal(MediaStatus.READY, previewAsset.Status);
        });
    }
}
