using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdPhoto.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCropUpdatedAtUtc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CropUpdatedAtUtc",
                table: "PhotoJobs",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CropUpdatedAtUtc",
                table: "PhotoJobs");
        }
    }
}
