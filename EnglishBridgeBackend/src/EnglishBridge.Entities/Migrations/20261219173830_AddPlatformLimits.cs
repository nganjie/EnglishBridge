using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnglishBridge.Entities.Migrations
{
    /// <inheritdoc />
    public partial class AddPlatformLimits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "daily_conversation_messages",
                table: "platform_settings",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "daily_corrections",
                table: "platform_settings",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "default_accent",
                table: "platform_settings",
                type: "character varying(5)",
                maxLength: 5,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "max_reviews_per_day",
                table: "platform_settings",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "new_items_per_day",
                table: "platform_settings",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "daily_conversation_messages",
                table: "platform_settings");

            migrationBuilder.DropColumn(
                name: "daily_corrections",
                table: "platform_settings");

            migrationBuilder.DropColumn(
                name: "default_accent",
                table: "platform_settings");

            migrationBuilder.DropColumn(
                name: "max_reviews_per_day",
                table: "platform_settings");

            migrationBuilder.DropColumn(
                name: "new_items_per_day",
                table: "platform_settings");
        }
    }
}
