using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class StudySchemaTests(TestDatabaseFixture database)
{
    [Fact]
    public async Task Migration_CreatesStudyTablesAndIndexes()
    {
        await using var context = database.CreateContext();
        var ct = TestContext.Current.CancellationToken;

        var indexes = await context.Database
            .SqlQueryRaw<string>("SELECT indexname AS \"Value\" FROM pg_indexes WHERE tablename IN ('review_cards', 'review_logs', 'learning_focus')")
            .ToListAsync(ct);

        indexes.ShouldContain("ix_review_cards_user_id_item_id_skill");
        indexes.ShouldContain("ix_review_cards_user_id_due");
        indexes.ShouldContain("pk_learning_focus");
        indexes.ShouldContain("ix_review_logs_card_id_reviewed_at");
    }
}
