using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Code123.Migrations;

/// <inheritdoc />
public partial class _20261130222323_AddQuestionTypeAndExpandQuestionText : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "QuestionText",
            table: "ExerciseQuestions",
            type: "nvarchar(max)",
            maxLength: 50000,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(1000)",
            oldMaxLength: 1000);

        migrationBuilder.AddColumn<string>(
            name: "QuestionType",
            table: "ExerciseQuestions",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "MultipleChoice");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "QuestionType",
            table: "ExerciseQuestions");

        migrationBuilder.AlterColumn<string>(
            name: "QuestionText",
            table: "ExerciseQuestions",
            type: "nvarchar(1000)",
            maxLength: 1000,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(max)",
            oldMaxLength: 50000);
    }
}
