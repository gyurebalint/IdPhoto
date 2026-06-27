using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace IdPhoto.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PhotoFiles",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PhotoJobId = table.Column<long>(type: "bigint", nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    StoragePath = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ByteSize = table.Column<long>(type: "bigint", nullable: false),
                    PixelWidth = table.Column<int>(type: "integer", nullable: false),
                    PixelHeight = table.Column<int>(type: "integer", nullable: false),
                    Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhotoFiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PhotoJobs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    OriginalFileId = table.Column<long>(type: "bigint", nullable: true),
                    PreviewFileId = table.Column<long>(type: "bigint", nullable: true),
                    TargetDocumentType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    OutputWidthRatio = table.Column<int>(type: "integer", nullable: false),
                    OutputHeightRatio = table.Column<int>(type: "integer", nullable: false),
                    CropX = table.Column<int>(type: "integer", nullable: true),
                    CropY = table.Column<int>(type: "integer", nullable: true),
                    CropWidth = table.Column<int>(type: "integer", nullable: true),
                    CropHeight = table.Column<int>(type: "integer", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    FailureReason = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhotoJobs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PhotoJobs_PhotoFiles_OriginalFileId",
                        column: x => x.OriginalFileId,
                        principalTable: "PhotoFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PhotoJobs_PhotoFiles_PreviewFileId",
                        column: x => x.PreviewFileId,
                        principalTable: "PhotoFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PhotoFiles_PhotoJobId",
                table: "PhotoFiles",
                column: "PhotoJobId");

            migrationBuilder.CreateIndex(
                name: "IX_PhotoJobs_OriginalFileId",
                table: "PhotoJobs",
                column: "OriginalFileId");

            migrationBuilder.CreateIndex(
                name: "IX_PhotoJobs_PreviewFileId",
                table: "PhotoJobs",
                column: "PreviewFileId");

            migrationBuilder.CreateIndex(
                name: "IX_PhotoJobs_PublicId",
                table: "PhotoJobs",
                column: "PublicId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_PhotoFiles_PhotoJobs_PhotoJobId",
                table: "PhotoFiles",
                column: "PhotoJobId",
                principalTable: "PhotoJobs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PhotoFiles_PhotoJobs_PhotoJobId",
                table: "PhotoFiles");

            migrationBuilder.DropTable(
                name: "PhotoJobs");

            migrationBuilder.DropTable(
                name: "PhotoFiles");
        }
    }
}
