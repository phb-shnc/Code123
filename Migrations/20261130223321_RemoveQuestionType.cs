using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Code123.Migrations;

/// <inheritdoc />
public partial class _20261130223321_RemoveQuestionType : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "QuestionType",
            table: "ExerciseQuestions");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "QuestionType",
            table: "ExerciseQuestions",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "");
    }
}
