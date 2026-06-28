using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdPhoto.Api.Data.Migrations
{
    /// <inheritdoc />
    [Migration("20260627123000_AddOutputSourceCrop")]
    public partial class AddOutputSourceCrop : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SourceCropHeight",
                table: "PhotoFiles",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceCropWidth",
                table: "PhotoFiles",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceCropX",
                table: "PhotoFiles",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceCropY",
                table: "PhotoFiles",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SourceCropHeight",
                table: "PhotoFiles");

            migrationBuilder.DropColumn(
                name: "SourceCropWidth",
                table: "PhotoFiles");

            migrationBuilder.DropColumn(
                name: "SourceCropX",
                table: "PhotoFiles");

            migrationBuilder.DropColumn(
                name: "SourceCropY",
                table: "PhotoFiles");
        }
    }
}
