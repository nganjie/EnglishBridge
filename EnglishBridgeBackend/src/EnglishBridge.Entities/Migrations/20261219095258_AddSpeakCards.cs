using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnglishBridge.Entities.Migrations
{
    /// <summary>
    /// Carte « dire » pour chaque élément déjà vu, due tout de suite : le plafond des révisions du jour
    /// les étale sur les jours suivants (spec prononciation, PR6).
    /// </summary>
    public partial class AddSpeakCards : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO review_cards (id, user_id, item_id, skill, state, step, due, reps, lapses, created_at)
                SELECT gen_random_uuid(), c.user_id, c.item_id, 'Speak', 'Learning', 0, now(), 0, 0, now()
                FROM review_cards c
                WHERE c.skill = 'Recognize'
                  AND NOT EXISTS (
                      SELECT 1 FROM review_cards s
                      WHERE s.user_id = c.user_id AND s.item_id = c.item_id AND s.skill = 'Speak');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM review_logs WHERE card_id IN (SELECT id FROM review_cards WHERE skill = 'Speak');
                DELETE FROM review_cards WHERE skill = 'Speak';
                """);
        }
    }
}
