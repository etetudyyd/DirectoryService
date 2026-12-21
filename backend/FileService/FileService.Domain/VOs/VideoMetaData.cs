using CSharpFunctionalExtensions;
using Shared.SharedKernel;

namespace DirectoryService.VOs;

public sealed record VideoMetaData
{
    public TimeSpan Duration { get; }

    public int Width { get; }

    public int Height { get; }

    private VideoMetaData(TimeSpan duration, int width, int height)
    {
        Duration = duration;
        Width = width;
        Height = height;
    }

    public static Result<VideoMetaData, Error> Create(TimeSpan duration, int width, int height)
    {
        if (duration == TimeSpan.Zero)
            return GeneralErrors.General.ValueIsInvalid("duration");

        if (width <= 0 || height <= 0)
            return GeneralErrors.General.ValueIsInvalid("resolution");

        return new VideoMetaData(duration, width, height);
    }
}