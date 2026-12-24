using DirectoryService;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using FileService;

#nullable disable

namespace FileService.Migrations;

[DbContext(typeof(FileServiceDbContext))]
[Migration("20261217100000_AddVideoPreviewAssetId")]
public partial class AddVideoPreviewAssetId : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "preview_asset_id",
            schema: "FileService",
            table: "media_assets",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_media_assets_preview_asset_id",
            schema: "FileService",
            table: "media_assets",
            column: "preview_asset_id");

        migrationBuilder.AddForeignKey(
            name: "FK_media_assets_media_assets_preview_asset_id",
            schema: "FileService",
            table: "media_assets",
            column: "preview_asset_id",
            principalSchema: "FileService",
            principalTable: "media_assets",
            principalColumn: "id",
            onDelete: ReferentialAction.SetNull);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_media_assets_media_assets_preview_asset_id",
            schema: "FileService",
            table: "media_assets");

        migrationBuilder.DropIndex(
            name: "IX_media_assets_preview_asset_id",
            schema: "FileService",
            table: "media_assets");

        migrationBuilder.DropColumn(
            name: "preview_asset_id",
            schema: "FileService",
            table: "media_assets");
    }
}
