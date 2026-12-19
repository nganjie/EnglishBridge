using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnglishBridge.Entities.Migrations
{
    /// <inheritdoc />
    public partial class AddLearnerMistakes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "learner_mistakes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    original = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    correction = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    normalized_original = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    normalized_correction = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    explanation = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    category = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: true),
                    source = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    occurrences = table.Column<int>(type: "integer", nullable: false),
                    first_seen_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_seen_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_learner_mistakes", x => x.id);
                    table.ForeignKey(
                        name: "fk_learner_mistakes_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_learner_mistakes_normalized_original_normalized_correction",
                table: "learner_mistakes",
                columns: new[] { "normalized_original", "normalized_correction" });

            migrationBuilder.CreateIndex(
                name: "ix_learner_mistakes_user_id_normalized_original_normalized_cor",
                table: "learner_mistakes",
                columns: new[] { "user_id", "normalized_original", "normalized_correction" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "learner_mistakes");
        }
    }
}
