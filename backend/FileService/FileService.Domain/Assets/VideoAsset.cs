using CSharpFunctionalExtensions;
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
    public const string STREAM_PLAYLIST_PATTERN = "%v_stream.m3u8";
    public const string SEGMENT_FILE_PATTERN = "%v_%06d.ts";

    public static readonly string[] AllowedExtensions = ["mp4", "mkv", "avi", "mov"];

    public StorageKey HlsRootKey { get; private set; }

    public VideoMetadata? MetaData { get; private set; }

    public Guid? PreviewAssetId { get; private set; }

    public VideoAsset() { }


    private VideoAsset(
        Guid id,
        MediaData mediaData,
        MediaStatus status,
        MediaOwner owner,
        StorageKey key)
        : base(id, mediaData, status, Types.AssetType.VIDEO, owner, key)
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

    public void SetMetaData(VideoMetadata mediaData)
    {
        MetaData = mediaData;
    }

    public UnitResult<Error> SetPreviewAssetId(Guid previewAssetId)
    {
        if (Status != MediaStatus.PROCESSING)
            return Error.Validation("video.invalid.status", "Preview can only be set while the video is processing");
        if (previewAssetId == Guid.Empty)
            return GeneralErrors.General.ValueIsInvalid(nameof(previewAssetId));

        PreviewAssetId = previewAssetId;
        UpdatedAt = DateTime.UtcNow;
        return UnitResult.Success<Error>();
    }

    public Result<StorageKey, Error> GetHlsRootKey()
    {
        return StorageKey.Create(BUCKET, HLS_PREFIX, Id.ToString());
    }

    public Result<StorageKey, Error> GetHlsMasterPlaylistKey()
    {
        Result<StorageKey, Error> hlsRoot = GetHlsRootKey();
        if (hlsRoot.IsFailure)
            return hlsRoot.Error;

        return hlsRoot.Value.AppendKey(MASTER_PLAYLIST_NAME);
    }

    public UnitResult<Error> SetHlsMasterPlaylistKey(StorageKey key)
    {
        if (Status != MediaStatus.PROCESSING)
            return Error.Validation("video.invalid.status", "This asset type does not support processing");

        Key = key;
        UpdatedAt = DateTime.UtcNow;

        return UnitResult.Success<Error>();
    }

    public UnitResult<Error> CompleteProcessing()
    {
        if (Status != MediaStatus.PROCESSING)
            return Error.Validation("video.invalid.status", "Can only complete processing while the video is processing");

        Result<StorageKey, Error> hlsRootKeyResult = GetHlsRootKey();
        if (hlsRootKeyResult.IsFailure)
            return hlsRootKeyResult.Error;

        Result<StorageKey, Error> masterPlaylistKeyResult = GetHlsMasterPlaylistKey();
        if (masterPlaylistKeyResult.IsFailure)
            return masterPlaylistKeyResult.Error;

        HlsRootKey = hlsRootKeyResult.Value;
        Key = masterPlaylistKeyResult.Value;
        Status = MediaStatus.READY;
        UpdatedAt = DateTime.UtcNow;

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
