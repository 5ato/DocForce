using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DocForce.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NewSeedPermissionData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Permissions",
                columns: new[] { "Id", "CreatedAt", "Name", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("01a251a9-05dd-7262-92f2-c202f8de2966"), new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Utc), "proposal.create", new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("01a25205-04d6-764e-ac29-9cc88ff2cd6e"), new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Utc), "proposal.vote", new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Utc) }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("01a251a9-05dd-7262-92f2-c202f8de2966"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("01a25205-04d6-764e-ac29-9cc88ff2cd6e"));
        }
    }
}
