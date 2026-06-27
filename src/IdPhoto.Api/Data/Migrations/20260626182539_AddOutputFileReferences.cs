using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdPhoto.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOutputFileReferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "DigitalOutputFileId",
                table: "PhotoJobs",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "PrintSheetFileId",
                table: "PhotoJobs",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhotoJobs_DigitalOutputFileId",
                table: "PhotoJobs",
                column: "DigitalOutputFileId");

            migrationBuilder.CreateIndex(
                name: "IX_PhotoJobs_PrintSheetFileId",
                table: "PhotoJobs",
                column: "PrintSheetFileId");

            migrationBuilder.AddForeignKey(
                name: "FK_PhotoJobs_PhotoFiles_DigitalOutputFileId",
                table: "PhotoJobs",
                column: "DigitalOutputFileId",
                principalTable: "PhotoFiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PhotoJobs_PhotoFiles_PrintSheetFileId",
                table: "PhotoJobs",
                column: "PrintSheetFileId",
                principalTable: "PhotoFiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PhotoJobs_PhotoFiles_DigitalOutputFileId",
                table: "PhotoJobs");

            migrationBuilder.DropForeignKey(
                name: "FK_PhotoJobs_PhotoFiles_PrintSheetFileId",
                table: "PhotoJobs");

            migrationBuilder.DropIndex(
                name: "IX_PhotoJobs_DigitalOutputFileId",
                table: "PhotoJobs");

            migrationBuilder.DropIndex(
                name: "IX_PhotoJobs_PrintSheetFileId",
                table: "PhotoJobs");

            migrationBuilder.DropColumn(
                name: "DigitalOutputFileId",
                table: "PhotoJobs");

            migrationBuilder.DropColumn(
                name: "PrintSheetFileId",
                table: "PhotoJobs");
        }
    }
}
