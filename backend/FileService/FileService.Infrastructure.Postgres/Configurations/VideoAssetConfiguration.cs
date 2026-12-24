using DirectoryService.Assets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DirectoryService.Configurations;

public sealed class VideoAssetConfiguration : IEntityTypeConfiguration<VideoAsset>
{
    public void Configure(EntityTypeBuilder<VideoAsset> builder)
    {
        builder.OwnsOne(x => x.MetaData, metadata => metadata.ToJson("metadata"));

        builder.Property(x => x.PreviewAssetId).HasColumnName("preview_asset_id");
        builder.HasOne<PreviewAsset>()
            .WithMany()
            .HasForeignKey(x => x.PreviewAssetId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
