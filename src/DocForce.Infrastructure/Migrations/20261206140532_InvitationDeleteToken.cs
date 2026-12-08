using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocForce.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InvitationDeleteToken : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invitation_Communities_CommunityId",
                table: "Invitation");

            migrationBuilder.DropForeignKey(
                name: "FK_Invitation_Roles_RoleId",
                table: "Invitation");

            migrationBuilder.DropForeignKey(
                name: "FK_Invitation_Users_CreatedBy",
                table: "Invitation");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Invitation",
                table: "Invitation");

            migrationBuilder.DropIndex(
                name: "IX_Invitation_TokenHash",
                table: "Invitation");

            migrationBuilder.DropColumn(
                name: "TokenHash",
                table: "Invitation");

            migrationBuilder.RenameTable(
                name: "Invitation",
                newName: "Invitations");

            migrationBuilder.RenameIndex(
                name: "IX_Invitation_RoleId",
                table: "Invitations",
                newName: "IX_Invitations_RoleId");

            migrationBuilder.RenameIndex(
                name: "IX_Invitation_CreatedBy",
                table: "Invitations",
                newName: "IX_Invitations_CreatedBy");

            migrationBuilder.RenameIndex(
                name: "IX_Invitation_CommunityId",
                table: "Invitations",
                newName: "IX_Invitations_CommunityId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Invitations",
                table: "Invitations",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Invitations_Communities_CommunityId",
                table: "Invitations",
                column: "CommunityId",
                principalTable: "Communities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Invitations_Roles_RoleId",
                table: "Invitations",
                column: "RoleId",
                principalTable: "Roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invitations_Users_CreatedBy",
                table: "Invitations",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invitations_Communities_CommunityId",
                table: "Invitations");

            migrationBuilder.DropForeignKey(
                name: "FK_Invitations_Roles_RoleId",
                table: "Invitations");

            migrationBuilder.DropForeignKey(
                name: "FK_Invitations_Users_CreatedBy",
                table: "Invitations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Invitations",
                table: "Invitations");

            migrationBuilder.RenameTable(
                name: "Invitations",
                newName: "Invitation");

            migrationBuilder.RenameIndex(
                name: "IX_Invitations_RoleId",
                table: "Invitation",
                newName: "IX_Invitation_RoleId");

            migrationBuilder.RenameIndex(
                name: "IX_Invitations_CreatedBy",
                table: "Invitation",
                newName: "IX_Invitation_CreatedBy");

            migrationBuilder.RenameIndex(
                name: "IX_Invitations_CommunityId",
                table: "Invitation",
                newName: "IX_Invitation_CommunityId");

            migrationBuilder.AddColumn<string>(
                name: "TokenHash",
                table: "Invitation",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Invitation",
                table: "Invitation",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_Invitation_TokenHash",
                table: "Invitation",
                column: "TokenHash",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Invitation_Communities_CommunityId",
                table: "Invitation",
                column: "CommunityId",
                principalTable: "Communities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Invitation_Roles_RoleId",
                table: "Invitation",
                column: "RoleId",
                principalTable: "Roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invitation_Users_CreatedBy",
                table: "Invitation",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
