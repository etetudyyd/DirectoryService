using CSharpFunctionalExtensions;
using DirectoryService.Assets;
using DirectoryService.Types;
using DirectoryService.VOs;
using Shared.SharedKernel;

namespace DirectoryService.VideoProcessing;

public sealed class VideoAssetTests
{
    private static readonly Guid OwnerId = Guid.Parse("d64836a5-07e9-4efe-a653-0aabc2b1b2f3");

    [Theory]
    [InlineData("clip.mp4", "video/mp4")]
    [InlineData("clip.MKV", "video/x-matroska")]
    [InlineData("clip.avi", "video/x-msvideo")]
    [InlineData("clip.mov", "video/quicktime")]
    public void CreateVideoAsset_Should_AcceptSupportedVideoFiles(string fileName, string contentType)
    {
        // Arrange
        // Act
        var result = CreateAsset(fileName, contentType, 1024);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(AssetType.VIDEO, result.Value.AssetType);
        Assert.Equal(MediaStatus.UPLOADING, result.Value.Status);
        Assert.Equal(VideoAsset.BUCKET, result.Value.UploadKey.Bucket);
        Assert.Equal(result.Value.Id.ToString(), result.Value.UploadKey.Key);
    }

    [Theory]
    [InlineData("clip.txt", "video/mp4", 1024)]
    [InlineData("clip.mp4", "image/mp4", 1024)]
    [InlineData("clip.mp4", "video/mp4", 5368709121)]
    public void CreateVideoAsset_Should_Fail_WhenFileIsInvalid(string fileName, string contentType, long size)
    {
        // Arrange
        // Act
        var result = CreateAsset(fileName, contentType, size);

        // Assert
        Assert.True(result.IsFailure);
    }

    [Fact]
    public void CreateVideoAsset_Should_AcceptFileAtMaximumSize()
    {
        // Arrange
        // Act
        var result = CreateAsset("clip.mp4", "video/mp4", VideoAsset.MAX_SIZE);

        // Assert
        Assert.True(result.IsSuccess);
    }

    private static Result<VideoAsset, Error> CreateAsset(
        string fileName,
        string contentType,
        long size)
    {
        var nameResult = FileName.Create(fileName);
        var contentTypeResult = ContentType.Create(contentType);
        var ownerResult = MediaOwner.ForDepartment(OwnerId);
        Assert.True(nameResult.IsSuccess);
        Assert.True(contentTypeResult.IsSuccess);
        Assert.True(ownerResult.IsSuccess);

        var mediaDataResult = MediaData.Create(nameResult.Value, contentTypeResult.Value, size, 1);
        Assert.True(mediaDataResult.IsSuccess);

        return VideoAsset.CreateForUpload(Guid.NewGuid(), mediaDataResult.Value, ownerResult.Value);
    }
}
