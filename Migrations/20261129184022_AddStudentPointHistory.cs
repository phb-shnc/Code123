using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Code123.Migrations;

/// <inheritdoc />
public partial class _20261129184022_AddStudentPointHistory : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "StudentPointHistory",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<int>(type: "int", nullable: false),
                LessonId = table.Column<int>(type: "int", nullable: false),
                Points = table.Column<int>(type: "int", nullable: false),
                ActivityType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                EarnedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudentPointHistory", x => x.Id);
                table.ForeignKey(
                    name: "FK_StudentPointHistory_Lessons_LessonId",
                    column: x => x.LessonId,
                    principalTable: "Lessons",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_StudentPointHistory_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StudentPointHistory_LessonId",
            table: "StudentPointHistory",
            column: "LessonId");

        migrationBuilder.CreateIndex(
            name: "IX_StudentPointHistory_UserId_EarnedAt",
            table: "StudentPointHistory",
            columns: new[] { "UserId", "EarnedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "StudentPointHistory");
    }
}
