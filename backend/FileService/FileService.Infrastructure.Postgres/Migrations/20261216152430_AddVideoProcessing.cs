using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DirectoryService.Migrations
{
    /// <inheritdoc />
    public partial class AddVideoProcessing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "final_key",
                schema: "FileService",
                table: "media_assets");

            migrationBuilder.AlterColumn<string>(
                name: "raw_key",
                schema: "FileService",
                table: "media_assets",
                type: "jsonb",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "jsonb");

            migrationBuilder.AddColumn<string>(
                name: "key",
                schema: "FileService",
                table: "media_assets",
                type: "jsonb",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "video_processes",
                schema: "FileService",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    video_asset_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    processing_percentage = table.Column<int>(type: "integer", nullable: false),
                    error_message = table.Column<string>(type: "text", nullable: true),
                    is_critical_error = table.Column<bool>(type: "boolean", nullable: false),
                    retry_count = table.Column<int>(type: "integer", nullable: false),
                    max_retries = table.Column<int>(type: "integer", nullable: false),
                    next_retry_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_video_processes", x => x.id);
                    table.ForeignKey(
                        name: "FK_video_processes_media_assets_video_asset_id",
                        column: x => x.video_asset_id,
                        principalSchema: "FileService",
                        principalTable: "media_assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "video_processing_steps",
                schema: "FileService",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    step_type = table.Column<string>(type: "text", nullable: false),
                    step_order = table.Column<int>(type: "integer", nullable: false),
                    weight = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    result_data = table.Column<string>(type: "text", nullable: true),
                    error_message = table.Column<string>(type: "text", nullable: true),
                    started_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    video_process_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_video_processing_steps", x => x.id);
                    table.ForeignKey(
                        name: "FK_video_processing_steps_video_processes_video_process_id",
                        column: x => x.video_process_id,
                        principalSchema: "FileService",
                        principalTable: "video_processes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_video_processes_status_next_retry_at",
                schema: "FileService",
                table: "video_processes",
                columns: new[] { "status", "next_retry_at" });

            migrationBuilder.CreateIndex(
                name: "IX_video_processes_video_asset_id",
                schema: "FileService",
                table: "video_processes",
                column: "video_asset_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_video_processing_steps_video_process_id",
                schema: "FileService",
                table: "video_processing_steps",
                column: "video_process_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "video_processing_steps",
                schema: "FileService");

            migrationBuilder.DropTable(
                name: "video_processes",
                schema: "FileService");

            migrationBuilder.DropColumn(
                name: "key",
                schema: "FileService",
                table: "media_assets");

            migrationBuilder.AlterColumn<string>(
                name: "raw_key",
                schema: "FileService",
                table: "media_assets",
                type: "jsonb",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "jsonb",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "final_key",
                schema: "FileService",
                table: "media_assets",
                type: "jsonb",
                nullable: false,
                defaultValue: "");
        }
    }
}
