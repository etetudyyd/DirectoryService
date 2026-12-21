using CSharpFunctionalExtensions;
using DirectoryService.MediaProcessing;
using DirectoryService.Types;
using DirectoryService.VOs;
using Shared.SharedKernel;

namespace DirectoryService.Assets;

public class VideoAsset : MediaAsset
{
    public const long MAX_SIZE = 5_368_709_120; // 5 GB
    public const string BUCKET = "videos";
    public const string ALLOWED_CONTENT_TYPE = "video";
    public const string RAW_PREFIX = "raw";
    public const string HLS_PREFIX = "hls";
    public const string MASTER_PLAYLIST_NAME = "master.m3u8";

    public static readonly string[] AllowedExtensions = ["mp4", "mkv", "avi", "mov"];

    public VideoMetaData? MetaData { get; private set; }

    public StorageKey HlsRootKey { get; private set; }

    public VideoAsset() { }


    private VideoAsset(
        Guid id,
        MediaData mediaData,
        MediaStatus status,
        MediaOwner owner,
        StorageKey key)
        : base(id, mediaData, status, AssetType.VIDEO, owner, key)
    {
    }

    protected override bool RequiresProcessing() => true;

    public static UnitResult<Error> ValidateForUpload(MediaData mediaData)
    {
        if(!AllowedExtensions.Contains(mediaData.FileName.Extension))
            return Error.Validation("video.invalid.extension", $"File extension must be one of: {string.Join(", ", AllowedExtensions)}");
        if(mediaData.ContentType.Category != MediaType.VIDEO)
            return Error.Validation("video.invalid.content-type", $"File content type must be {ALLOWED_CONTENT_TYPE}");

        if(mediaData.Size > MAX_SIZE)
            return Error.Validation("video.invalid.size", $"File size must be less than {MAX_SIZE} bytes");

        return UnitResult.Success<Error>();
    }

    public static Result<VideoAsset, Error> CreateForUpload(
        Guid id,
        MediaData mediaData,
        MediaOwner owner)
    {
        var validationResult = ValidateForUpload(mediaData);
        if (validationResult.IsFailure)
            return validationResult.Error;

        Result<StorageKey, Error> key = StorageKey.Create(BUCKET, null, id.ToString());
        if (key.IsFailure)
            return key.Error;

        return new VideoAsset(
            id,
            mediaData,
            MediaStatus.UPLOADING,
            owner,
            key.Value);

    }

    public void SetMetaData(VideoMetaData mediaData)
    {
        MetaData = mediaData;
    }

    public UnitResult<Error> CompleteProcessing(DateTime timestamp)
    {
        Result<StorageKey, Error> newHlsRootKeyResult = HlsRootKey.AppendSegment(MASTER_PLAYLIST_NAME);
        if (newHlsRootKeyResult.IsFailure)
            return newHlsRootKeyResult.Error;

        HlsRootKey = newHlsRootKeyResult.Value;

        MarkReady(HlsRootKey, timestamp);

        return UnitResult.Success<Error>();
    }

    public UnitResult<Error> FailProcessing(DateTime timestamp)
    {
        MarkFailed(timestamp);

        return UnitResult.Success<Error>();
    }

    public UnitResult<Error> StartProcessing()
    {
        if (Status != MediaStatus.UPLOADED)
            return Error.Validation("asset.invalid.status.transition", "Can only start processing from UPLOADED status");

        if (!RequiresProcessing())
            return Error.Validation("asset.processing.not.required", "This asset type does not require processing");

        Status = MediaStatus.PROCESSING;
        UpdatedAt = DateTime.UtcNow;

        return UnitResult.Success<Error>();
    }

}