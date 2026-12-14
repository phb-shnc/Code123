using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Code123.Migrations;

/// <inheritdoc />
public partial class _20261201050243_AddFillInTheBlanksSupport : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "BlankAnswers",
            table: "ExerciseQuestions",
            type: "nvarchar(max)",
            maxLength: 50000,
            nullable: false,
            defaultValue: "[]");

        migrationBuilder.AddColumn<string>(
            name: "CodeSnippet",
            table: "ExerciseQuestions",
            type: "nvarchar(max)",
            maxLength: 50000,
            nullable: false,
            defaultValue: "");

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
            name: "BlankAnswers",
            table: "ExerciseQuestions");

        migrationBuilder.DropColumn(
            name: "CodeSnippet",
            table: "ExerciseQuestions");

        migrationBuilder.DropColumn(
            name: "QuestionType",
            table: "ExerciseQuestions");
    }
}
