using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocForce.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InvitationRoleFKCascade : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invitations_Roles_RoleId",
                table: "Invitations");

            migrationBuilder.AddForeignKey(
                name: "FK_Invitations_Roles_RoleId",
                table: "Invitations",
                column: "RoleId",
                principalTable: "Roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invitations_Roles_RoleId",
                table: "Invitations");

            migrationBuilder.AddForeignKey(
                name: "FK_Invitations_Roles_RoleId",
                table: "Invitations",
                column: "RoleId",
                principalTable: "Roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
