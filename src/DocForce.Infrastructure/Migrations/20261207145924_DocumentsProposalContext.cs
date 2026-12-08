using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocForce.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DocumentsProposalContext : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Document_Communities_CommunityId",
                table: "Document");

            migrationBuilder.DropForeignKey(
                name: "FK_Document_Users_OwnerId",
                table: "Document");

            migrationBuilder.DropForeignKey(
                name: "FK_Document_VersionDocument_CurrentVersionId",
                table: "Document");

            migrationBuilder.DropForeignKey(
                name: "FK_Proposal_Document_DocumentId",
                table: "Proposal");

            migrationBuilder.DropForeignKey(
                name: "FK_Proposal_Users_AuthorId",
                table: "Proposal");

            migrationBuilder.DropForeignKey(
                name: "FK_Proposal_VersionDocument_BaseVersionId",
                table: "Proposal");

            migrationBuilder.DropForeignKey(
                name: "FK_ProposalVote_Proposal_ProposalId",
                table: "ProposalVote");

            migrationBuilder.DropForeignKey(
                name: "FK_ProposalVote_Users_UserId",
                table: "ProposalVote");

            migrationBuilder.DropForeignKey(
                name: "FK_VersionDocument_Document_DocumentId",
                table: "VersionDocument");

            migrationBuilder.DropForeignKey(
                name: "FK_VersionDocument_Proposal_ProposalId",
                table: "VersionDocument");

            migrationBuilder.DropForeignKey(
                name: "FK_VersionDocument_Users_AuthorId",
                table: "VersionDocument");

            migrationBuilder.DropForeignKey(
                name: "FK_VersionDocument_VersionDocument_ParentVersionId",
                table: "VersionDocument");

            migrationBuilder.DropPrimaryKey(
                name: "PK_VersionDocument",
                table: "VersionDocument");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ProposalVote",
                table: "ProposalVote");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Proposal",
                table: "Proposal");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Document",
                table: "Document");

            migrationBuilder.RenameTable(
                name: "VersionDocument",
                newName: "VersionDocuments");

            migrationBuilder.RenameTable(
                name: "ProposalVote",
                newName: "ProposalVotes");

            migrationBuilder.RenameTable(
                name: "Proposal",
                newName: "Proposals");

            migrationBuilder.RenameTable(
                name: "Document",
                newName: "Documents");

            migrationBuilder.RenameIndex(
                name: "IX_VersionDocument_ProposalId",
                table: "VersionDocuments",
                newName: "IX_VersionDocuments_ProposalId");

            migrationBuilder.RenameIndex(
                name: "IX_VersionDocument_ParentVersionId",
                table: "VersionDocuments",
                newName: "IX_VersionDocuments_ParentVersionId");

            migrationBuilder.RenameIndex(
                name: "IX_VersionDocument_DocumentId_Version",
                table: "VersionDocuments",
                newName: "IX_VersionDocuments_DocumentId_Version");

            migrationBuilder.RenameIndex(
                name: "IX_VersionDocument_AuthorId",
                table: "VersionDocuments",
                newName: "IX_VersionDocuments_AuthorId");

            migrationBuilder.RenameIndex(
                name: "IX_ProposalVote_UserId_Decision",
                table: "ProposalVotes",
                newName: "IX_ProposalVotes_UserId_Decision");

            migrationBuilder.RenameIndex(
                name: "IX_ProposalVote_ProposalId_UserId",
                table: "ProposalVotes",
                newName: "IX_ProposalVotes_ProposalId_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_Proposal_Status_ExpiresAt",
                table: "Proposals",
                newName: "IX_Proposals_Status_ExpiresAt");

            migrationBuilder.RenameIndex(
                name: "IX_Proposal_DocumentId_Status",
                table: "Proposals",
                newName: "IX_Proposals_DocumentId_Status");

            migrationBuilder.RenameIndex(
                name: "IX_Proposal_BaseVersionId",
                table: "Proposals",
                newName: "IX_Proposals_BaseVersionId");

            migrationBuilder.RenameIndex(
                name: "IX_Proposal_AuthorId",
                table: "Proposals",
                newName: "IX_Proposals_AuthorId");

            migrationBuilder.RenameIndex(
                name: "IX_Document_OwnerId",
                table: "Documents",
                newName: "IX_Documents_OwnerId");

            migrationBuilder.RenameIndex(
                name: "IX_Document_CurrentVersionId",
                table: "Documents",
                newName: "IX_Documents_CurrentVersionId");

            migrationBuilder.RenameIndex(
                name: "IX_Document_CommunityId_Slug",
                table: "Documents",
                newName: "IX_Documents_CommunityId_Slug");

            migrationBuilder.AddPrimaryKey(
                name: "PK_VersionDocuments",
                table: "VersionDocuments",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ProposalVotes",
                table: "ProposalVotes",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Proposals",
                table: "Proposals",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Documents",
                table: "Documents",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_Communities_CommunityId",
                table: "Documents",
                column: "CommunityId",
                principalTable: "Communities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_Users_OwnerId",
                table: "Documents",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_VersionDocuments_CurrentVersionId",
                table: "Documents",
                column: "CurrentVersionId",
                principalTable: "VersionDocuments",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Proposals_Documents_DocumentId",
                table: "Proposals",
                column: "DocumentId",
                principalTable: "Documents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Proposals_Users_AuthorId",
                table: "Proposals",
                column: "AuthorId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Proposals_VersionDocuments_BaseVersionId",
                table: "Proposals",
                column: "BaseVersionId",
                principalTable: "VersionDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProposalVotes_Proposals_ProposalId",
                table: "ProposalVotes",
                column: "ProposalId",
                principalTable: "Proposals",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProposalVotes_Users_UserId",
                table: "ProposalVotes",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_VersionDocuments_Documents_DocumentId",
                table: "VersionDocuments",
                column: "DocumentId",
                principalTable: "Documents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_VersionDocuments_Proposals_ProposalId",
                table: "VersionDocuments",
                column: "ProposalId",
                principalTable: "Proposals",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_VersionDocuments_Users_AuthorId",
                table: "VersionDocuments",
                column: "AuthorId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_VersionDocuments_VersionDocuments_ParentVersionId",
                table: "VersionDocuments",
                column: "ParentVersionId",
                principalTable: "VersionDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Documents_Communities_CommunityId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_Users_OwnerId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_VersionDocuments_CurrentVersionId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Proposals_Documents_DocumentId",
                table: "Proposals");

            migrationBuilder.DropForeignKey(
                name: "FK_Proposals_Users_AuthorId",
                table: "Proposals");

            migrationBuilder.DropForeignKey(
                name: "FK_Proposals_VersionDocuments_BaseVersionId",
                table: "Proposals");

            migrationBuilder.DropForeignKey(
                name: "FK_ProposalVotes_Proposals_ProposalId",
                table: "ProposalVotes");

            migrationBuilder.DropForeignKey(
                name: "FK_ProposalVotes_Users_UserId",
                table: "ProposalVotes");

            migrationBuilder.DropForeignKey(
                name: "FK_VersionDocuments_Documents_DocumentId",
                table: "VersionDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_VersionDocuments_Proposals_ProposalId",
                table: "VersionDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_VersionDocuments_Users_AuthorId",
                table: "VersionDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_VersionDocuments_VersionDocuments_ParentVersionId",
                table: "VersionDocuments");

            migrationBuilder.DropPrimaryKey(
                name: "PK_VersionDocuments",
                table: "VersionDocuments");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ProposalVotes",
                table: "ProposalVotes");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Proposals",
                table: "Proposals");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Documents",
                table: "Documents");

            migrationBuilder.RenameTable(
                name: "VersionDocuments",
                newName: "VersionDocument");

            migrationBuilder.RenameTable(
                name: "ProposalVotes",
                newName: "ProposalVote");

            migrationBuilder.RenameTable(
                name: "Proposals",
                newName: "Proposal");

            migrationBuilder.RenameTable(
                name: "Documents",
                newName: "Document");

            migrationBuilder.RenameIndex(
                name: "IX_VersionDocuments_ProposalId",
                table: "VersionDocument",
                newName: "IX_VersionDocument_ProposalId");

            migrationBuilder.RenameIndex(
                name: "IX_VersionDocuments_ParentVersionId",
                table: "VersionDocument",
                newName: "IX_VersionDocument_ParentVersionId");

            migrationBuilder.RenameIndex(
                name: "IX_VersionDocuments_DocumentId_Version",
                table: "VersionDocument",
                newName: "IX_VersionDocument_DocumentId_Version");

            migrationBuilder.RenameIndex(
                name: "IX_VersionDocuments_AuthorId",
                table: "VersionDocument",
                newName: "IX_VersionDocument_AuthorId");

            migrationBuilder.RenameIndex(
                name: "IX_ProposalVotes_UserId_Decision",
                table: "ProposalVote",
                newName: "IX_ProposalVote_UserId_Decision");

            migrationBuilder.RenameIndex(
                name: "IX_ProposalVotes_ProposalId_UserId",
                table: "ProposalVote",
                newName: "IX_ProposalVote_ProposalId_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_Proposals_Status_ExpiresAt",
                table: "Proposal",
                newName: "IX_Proposal_Status_ExpiresAt");

            migrationBuilder.RenameIndex(
                name: "IX_Proposals_DocumentId_Status",
                table: "Proposal",
                newName: "IX_Proposal_DocumentId_Status");

            migrationBuilder.RenameIndex(
                name: "IX_Proposals_BaseVersionId",
                table: "Proposal",
                newName: "IX_Proposal_BaseVersionId");

            migrationBuilder.RenameIndex(
                name: "IX_Proposals_AuthorId",
                table: "Proposal",
                newName: "IX_Proposal_AuthorId");

            migrationBuilder.RenameIndex(
                name: "IX_Documents_OwnerId",
                table: "Document",
                newName: "IX_Document_OwnerId");

            migrationBuilder.RenameIndex(
                name: "IX_Documents_CurrentVersionId",
                table: "Document",
                newName: "IX_Document_CurrentVersionId");

            migrationBuilder.RenameIndex(
                name: "IX_Documents_CommunityId_Slug",
                table: "Document",
                newName: "IX_Document_CommunityId_Slug");

            migrationBuilder.AddPrimaryKey(
                name: "PK_VersionDocument",
                table: "VersionDocument",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ProposalVote",
                table: "ProposalVote",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Proposal",
                table: "Proposal",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Document",
                table: "Document",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Document_Communities_CommunityId",
                table: "Document",
                column: "CommunityId",
                principalTable: "Communities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Document_Users_OwnerId",
                table: "Document",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Document_VersionDocument_CurrentVersionId",
                table: "Document",
                column: "CurrentVersionId",
                principalTable: "VersionDocument",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Proposal_Document_DocumentId",
                table: "Proposal",
                column: "DocumentId",
                principalTable: "Document",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Proposal_Users_AuthorId",
                table: "Proposal",
                column: "AuthorId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Proposal_VersionDocument_BaseVersionId",
                table: "Proposal",
                column: "BaseVersionId",
                principalTable: "VersionDocument",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProposalVote_Proposal_ProposalId",
                table: "ProposalVote",
                column: "ProposalId",
                principalTable: "Proposal",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProposalVote_Users_UserId",
                table: "ProposalVote",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_VersionDocument_Document_DocumentId",
                table: "VersionDocument",
                column: "DocumentId",
                principalTable: "Document",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_VersionDocument_Proposal_ProposalId",
                table: "VersionDocument",
                column: "ProposalId",
                principalTable: "Proposal",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_VersionDocument_Users_AuthorId",
                table: "VersionDocument",
                column: "AuthorId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_VersionDocument_VersionDocument_ParentVersionId",
                table: "VersionDocument",
                column: "ParentVersionId",
                principalTable: "VersionDocument",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
