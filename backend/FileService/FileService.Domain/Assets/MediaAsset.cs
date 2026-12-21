using CSharpFunctionalExtensions;
using DirectoryService.Types;
using DirectoryService.VOs;
using Shared.SharedKernel;

namespace DirectoryService.Assets;

public abstract class MediaAsset
{
    public Guid Id { get; protected set; }

    public MediaData MediaData { get; protected set; } = null!;

    public AssetType AssetType { get; protected set; }

    public MediaStatus Status { get; protected set; }

    public DateTime CreatedAt { get; protected set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; protected set; } = DateTime.UtcNow;

    public StorageKey? RawKey { get; protected set; }

    public StorageKey? Key { get; protected set; }

    public MediaOwner Owner { get; protected set; } = null!;

    public StorageKey UploadKey => RequiresProcessing() ? RawKey! : Key!;

    protected MediaAsset()
    {
    }

    protected MediaAsset(
        Guid id,
        MediaData mediaData,
        MediaStatus status,
        AssetType assetType,
        MediaOwner owner,
        StorageKey rawKey)
    {
        Id = id;
        MediaData = mediaData;
        Status = status;
        AssetType = assetType;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
        Owner = owner;
        RawKey = rawKey;
        Key = rawKey;
    }

    protected virtual bool RequiresProcessing() => false;

    public UnitResult<Error> MarkUploaded(DateTime timestamp)
    {
        if (Status is not MediaStatus.UPLOADING)
            return GeneralErrors.General.ValueIsInvalid(nameof(Status));

        Status = MediaStatus.UPLOADED;
        UpdatedAt = timestamp;

        return UnitResult.Success<Error>();
    }

    public UnitResult<Error> MarkReady(StorageKey finalKey, DateTime timestamp)
    {
        if (Status is not MediaStatus.UPLOADED)
        {
            return GeneralErrors.General.ValueIsInvalid(nameof(Status));
        }

        Status = MediaStatus.READY;
        UpdatedAt = timestamp;
        Key = finalKey;

        return UnitResult.Success<Error>();

    }

    public UnitResult<Error> MarkFailed(DateTime timestamp)
    {
        if (Status is not(MediaStatus.UPLOADED or MediaStatus.UPLOADING))
        {
            return GeneralErrors.General.ValueIsInvalid(nameof(Status));
        }

        Status = MediaStatus.FAILED;
        UpdatedAt = timestamp;

        return UnitResult.Success<Error>();

    }

    public UnitResult<Error> MarkDeleted(DateTime timestamp)
    {
        Status = MediaStatus.DELETED;
        UpdatedAt = timestamp;

        return UnitResult.Success<Error>();
    }

    public static Result<MediaAsset, Error> CreateForUpload(MediaData mediaData,  AssetType assetType, MediaOwner owner)
    {
        var assetId = Guid.NewGuid();

        switch (assetType)
        {
            case AssetType.VIDEO:
                var videoResult = VideoAsset.CreateForUpload(assetId, mediaData, owner);
                return videoResult.IsFailure ? videoResult.Error : videoResult.Value;
            case AssetType.PREVIEW:
                var previewResult = PreviewAsset.CreateForUpload(assetId, mediaData, owner);
                return previewResult.IsFailure ? previewResult.Error : previewResult.Value;
            default:
                throw new ArgumentOutOfRangeException(nameof(assetType), assetType, null);
        }
    }
}

public enum MediaStatus
{
    UPLOADING,
    UPLOADED,
    PROCESSING,
    READY,
    FAILED,
    DELETED,
}