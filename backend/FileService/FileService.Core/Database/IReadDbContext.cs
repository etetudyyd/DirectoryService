using DirectoryService.Assets;

namespace DirectoryService.Database;

public interface IReadDbContext
{
    IQueryable<MediaAsset> MediaAssetsRead { get; }

}