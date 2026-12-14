using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Code123.Migrations;

/// <inheritdoc />
public partial class _20261202155147_EnableCascadeDeleteForLearningPaths : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ExerciseQuestions_Lessons_LessonId",
            table: "ExerciseQuestions");

        migrationBuilder.DropForeignKey(
            name: "FK_Lessons_Units_UnitId",
            table: "Lessons");

        migrationBuilder.DropForeignKey(
            name: "FK_Units_LearningPaths_LearningPathId",
            table: "Units");

        migrationBuilder.AddForeignKey(
            name: "FK_ExerciseQuestions_Lessons_LessonId",
            table: "ExerciseQuestions",
            column: "LessonId",
            principalTable: "Lessons",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Lessons_Units_UnitId",
            table: "Lessons",
            column: "UnitId",
            principalTable: "Units",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Units_LearningPaths_LearningPathId",
            table: "Units",
            column: "LearningPathId",
            principalTable: "LearningPaths",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ExerciseQuestions_Lessons_LessonId",
            table: "ExerciseQuestions");

        migrationBuilder.DropForeignKey(
            name: "FK_Lessons_Units_UnitId",
            table: "Lessons");

        migrationBuilder.DropForeignKey(
            name: "FK_Units_LearningPaths_LearningPathId",
            table: "Units");

        migrationBuilder.AddForeignKey(
            name: "FK_ExerciseQuestions_Lessons_LessonId",
            table: "ExerciseQuestions",
            column: "LessonId",
            principalTable: "Lessons",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Lessons_Units_UnitId",
            table: "Lessons",
            column: "UnitId",
            principalTable: "Units",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Units_LearningPaths_LearningPathId",
            table: "Units",
            column: "LearningPathId",
            principalTable: "LearningPaths",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }
}
