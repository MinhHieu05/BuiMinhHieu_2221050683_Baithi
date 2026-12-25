using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanlyNN.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentImportDraft : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StudentImportDrafts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "TEXT", nullable: false),
                    PayloadJson = table.Column<string>(type: "TEXT", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentImportDrafts", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudentImportDrafts_ExpiresAt",
                table: "StudentImportDrafts",
                column: "ExpiresAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudentImportDrafts");
        }
    }
}
