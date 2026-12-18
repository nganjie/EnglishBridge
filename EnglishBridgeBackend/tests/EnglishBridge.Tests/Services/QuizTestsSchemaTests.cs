using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class QuizTestsSchemaTests(TestDatabaseFixture database)
{
    [Fact]
    public async Task Migration_CreatesExerciseAndTestTablesAndIndexes()
    {
        await using var context = database.CreateContext();
        var ct = TestContext.Current.CancellationToken;

        var indexes = await context.Database
            .SqlQueryRaw<string>("SELECT indexname AS \"Value\" FROM pg_indexes WHERE tablename IN ('exercises', 'test_results', 'lesson_views')")
            .ToListAsync(ct);

        indexes.ShouldContain("ix_exercises_theme_id_level_type_prompt");
        indexes.ShouldContain("ix_exercises_item_ids");
        indexes.ShouldContain("ix_test_results_user_id_kind_theme_id_level");
        indexes.ShouldContain("pk_lesson_views");
    }

    [Fact]
    public async Task ReviewLogOrigin_DefaultsToSession()
    {
        await using var context = database.CreateContext();
        var ct = TestContext.Current.CancellationToken;

        var defaults = await context.Database
            .SqlQueryRaw<string>("SELECT column_default AS \"Value\" FROM information_schema.columns WHERE table_name = 'review_logs' AND column_name = 'origin'")
            .ToListAsync(ct);

        defaults.ShouldHaveSingleItem().ShouldContain("Session");
    }
}
