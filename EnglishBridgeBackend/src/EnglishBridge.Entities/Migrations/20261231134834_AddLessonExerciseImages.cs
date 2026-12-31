using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnglishBridge.Entities.Migrations
{
    /// <inheritdoc />
    public partial class AddLessonExerciseImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "image_credit",
                table: "lessons",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "image_url",
                table: "lessons",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "image_credit",
                table: "exercises",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "image_url",
                table: "exercises",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "image_credit",
                table: "lessons");

            migrationBuilder.DropColumn(
                name: "image_url",
                table: "lessons");

            migrationBuilder.DropColumn(
                name: "image_credit",
                table: "exercises");

            migrationBuilder.DropColumn(
                name: "image_url",
                table: "exercises");
        }
    }
}
