using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Code123.Migrations;

/// <inheritdoc />
public partial class _20261202153935_AddStudentLearningPathEnrollments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "StudentLearningPathEnrollments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<int>(type: "int", nullable: false),
                LearningPathId = table.Column<int>(type: "int", nullable: false),
                EnrolledAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudentLearningPathEnrollments", x => x.Id);
                table.ForeignKey(
                    name: "FK_StudentLearningPathEnrollments_LearningPaths_LearningPathId",
                    column: x => x.LearningPathId,
                    principalTable: "LearningPaths",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_StudentLearningPathEnrollments_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StudentLearningPathEnrollments_LearningPathId",
            table: "StudentLearningPathEnrollments",
            column: "LearningPathId");

        migrationBuilder.CreateIndex(
            name: "IX_StudentLearningPathEnrollments_UserId_LearningPathId",
            table: "StudentLearningPathEnrollments",
            columns: new[] { "UserId", "LearningPathId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "StudentLearningPathEnrollments");
    }
}
