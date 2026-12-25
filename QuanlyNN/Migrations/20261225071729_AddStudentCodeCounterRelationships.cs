using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanlyNN.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentCodeCounterRelationships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_StudentCodeCounters_MajorId",
                table: "StudentCodeCounters",
                column: "MajorId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentCodeCounters_TrainingSystemId",
                table: "StudentCodeCounters",
                column: "TrainingSystemId");

            migrationBuilder.AddForeignKey(
                name: "FK_StudentCodeCounters_Majors_MajorId",
                table: "StudentCodeCounters",
                column: "MajorId",
                principalTable: "Majors",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StudentCodeCounters_TrainingSystems_TrainingSystemId",
                table: "StudentCodeCounters",
                column: "TrainingSystemId",
                principalTable: "TrainingSystems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StudentCodeCounters_Majors_MajorId",
                table: "StudentCodeCounters");

            migrationBuilder.DropForeignKey(
                name: "FK_StudentCodeCounters_TrainingSystems_TrainingSystemId",
                table: "StudentCodeCounters");

            migrationBuilder.DropIndex(
                name: "IX_StudentCodeCounters_MajorId",
                table: "StudentCodeCounters");

            migrationBuilder.DropIndex(
                name: "IX_StudentCodeCounters_TrainingSystemId",
                table: "StudentCodeCounters");
        }
    }
}
