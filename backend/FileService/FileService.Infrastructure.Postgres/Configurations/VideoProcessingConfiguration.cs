using DirectoryService.Assets;
using DirectoryService.MediaProcessing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DirectoryService.Configurations;

public class VideoProcessingConfiguration : IEntityTypeConfiguration<VideoProcess>
{
    public void Configure(EntityTypeBuilder<VideoProcess> builder)
    {
        builder.ToTable("video_processes");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.VideoAssetId).HasColumnName("video_asset_id");
        builder.Property(x => x.Status).HasConversion<string>().HasColumnName("status");
        builder.Property(x => x.ProcessingPercentage).HasColumnName("processing_percentage");
        builder.Property(x => x.ErrorMessage).HasColumnName("error_message");
        builder.Property(x => x.IsCriticalError).HasColumnName("is_critical_error");
        builder.Property(x => x.RetryCount).HasColumnName("retry_count");
        builder.Property(x => x.MaxRetries).HasColumnName("max_retries");
        builder.Property(x => x.NextRetryAt).HasColumnName("next_retry_at");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at");
        builder.Property(x => x.CompletedAt).HasColumnName("completed_at");

        builder.HasOne<VideoAsset>()
            .WithMany()
            .HasForeignKey(x => x.VideoAssetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.OwnsMany(x => x.Steps, stepBuilder =>
        {
            stepBuilder.ToTable("video_processing_steps");

            stepBuilder.WithOwner().HasForeignKey("video_process_id");
            stepBuilder.HasKey(x => x.Id);

            stepBuilder.Property(x => x.Id).HasColumnName("id");
            stepBuilder.Property(x => x.StepType).HasConversion<string>().HasColumnName("step_type");
            stepBuilder.Property(x => x.Order).HasColumnName("step_order");
            stepBuilder.Property(x => x.Weight).HasColumnName("weight");
            stepBuilder.Property(x => x.Status).HasConversion<string>().HasColumnName("status");
            stepBuilder.Property(x => x.ResultData).HasColumnName("result_data");
            stepBuilder.Property(x => x.ErrorMessage).HasColumnName("error_message");
            stepBuilder.Property(x => x.StartedAt).HasColumnName("started_at");
            stepBuilder.Property(x => x.CompletedAt).HasColumnName("completed_at");
        });

        builder.Navigation(x => x.Steps).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => new { x.Status, x.NextRetryAt });
        builder.HasIndex(x => x.VideoAssetId).IsUnique();
    }
}
