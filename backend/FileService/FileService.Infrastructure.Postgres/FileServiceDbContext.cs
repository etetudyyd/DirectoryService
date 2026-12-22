using DirectoryService.Assets;
using DirectoryService.Database;
using DirectoryService.MediaProcessing;
using DirectoryService.VOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DirectoryService;

public class FileServiceDbContext : DbContext, IReadDbContext
{
    public FileServiceDbContext(DbContextOptions<FileServiceDbContext> options)
        : base(options)
    {
    }

    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();

    public DbSet<VideoProcess> VideoProcesses => Set<VideoProcess>();

    public IQueryable<MediaAsset> MediaAssetsRead => MediaAssets.AsQueryable().AsNoTracking();


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("FileService");
        modelBuilder.Ignore<StorageKey>();

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FileServiceDbContext).Assembly);
    }
}