using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DocForce.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedPermission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Permissions",
                columns: new[] { "Id", "CreatedAt", "Name", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("01a22cdc-2610-74e3-8729-e50117d30d62"), new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Utc), "document.create", new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("01a22cdc-b3f5-7023-8746-d680de36ae06"), new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Utc), "document.update", new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("01a22cdc-cc85-7601-ba0b-0faa76a80b09"), new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Utc), "document.read", new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("01a22cdc-e9d8-70e8-a8ef-6b1e6aee92c1"), new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Utc), "document.delete", new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("01a22db8-7f7c-706a-a57e-739515df5f76"), new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Utc), "group.manage", new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Utc) }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("01a22cdc-2610-74e3-8729-e50117d30d62"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("01a22cdc-b3f5-7023-8746-d680de36ae06"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("01a22cdc-cc85-7601-ba0b-0faa76a80b09"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("01a22cdc-e9d8-70e8-a8ef-6b1e6aee92c1"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("01a22db8-7f7c-706a-a57e-739515df5f76"));
        }
    }
}
