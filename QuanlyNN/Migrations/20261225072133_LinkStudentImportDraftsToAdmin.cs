using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanlyNN.Migrations
{
    /// <inheritdoc />
    public partial class LinkStudentImportDraftsToAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_StudentImportDrafts_CreatedByUserId",
                table: "StudentImportDrafts",
                column: "CreatedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_StudentImportDrafts_AspNetUsers_CreatedByUserId",
                table: "StudentImportDrafts",
                column: "CreatedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StudentImportDrafts_AspNetUsers_CreatedByUserId",
                table: "StudentImportDrafts");

            migrationBuilder.DropIndex(
                name: "IX_StudentImportDrafts_CreatedByUserId",
                table: "StudentImportDrafts");
        }
    }
}
