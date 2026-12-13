using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocForce.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NewDocumentFKVersionDocument : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Documents_VersionDocuments_CurrentVersionId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_CurrentVersionId",
                table: "Documents");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Documents_CurrentVersionId",
                table: "Documents",
                column: "CurrentVersionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_VersionDocuments_CurrentVersionId",
                table: "Documents",
                column: "CurrentVersionId",
                principalTable: "VersionDocuments",
                principalColumn: "Id");
        }
    }
}
