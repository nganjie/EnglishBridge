using EnglishBridge.Api.Extensions;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Settings;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class PlatformSettingsServiceTests(TestDatabaseFixture database)
{
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    private async Task ResetAsync()
    {
        await using var context = database.CreateContext();
        await context.PlatformSettings.ExecuteUpdateAsync(
            s => s.SetProperty(x => x.NewItemsPerDay, (int?)null)
                .SetProperty(x => x.MaxReviewsPerDay, (int?)null)
                .SetProperty(x => x.DefaultAccent, (string?)null)
                .SetProperty(x => x.DailyCorrections, (int?)null)
                .SetProperty(x => x.DailyConversationMessages, (int?)null),
            ct);
    }

    [Fact]
    public async Task SavedLimits_Apply_AndDefaultsFollowConfiguration()
    {
        var learning = new LearningOptions { NewItemsPerDay = 10, MaxReviewsPerDay = 100 };
        var claude = new ClaudeOptions { DailyCorrections = 10, DailyConversationMessages = 60 };
        try
        {
            var service = TestSettings.Create(database, learning, claude);
            (await service.GetLimitsAsync(ct)).ShouldBe(new PlatformLimits(10, 100, "en-GB", 10, 60));

            var saved = await service.SaveLimitsAsync(new SaveLimitsRequest(15, 100, "en-US", 3, 60), ct);
            saved.Success.ShouldBeTrue(saved.ErrorCode);
            saved.Data!.Limits.ShouldBe(new PlatformLimits(15, 100, "en-US", 3, 60));
            saved.Data.Defaults.ShouldBe(new PlatformLimits(10, 100, "en-GB", 10, 60));

            await using (var context = database.CreateContext())
            {
                var row = await context.PlatformSettings.SingleAsync(ct);
                row.NewItemsPerDay.ShouldBe(15);
                row.MaxReviewsPerDay.ShouldBeNull();
                row.DailyConversationMessages.ShouldBeNull();
            }

            // Une valeur laissée à celle de la configuration suit la configuration quand elle change.
            var changed = TestSettings.Create(database, new LearningOptions { NewItemsPerDay = 10, MaxReviewsPerDay = 200 }, claude);
            (await changed.GetLimitsAsync(ct)).MaxReviewsPerDay.ShouldBe(200);
            (await changed.GetPublicAsync(ct)).Data!.DefaultAccent.ShouldBe("en-US");
        }
        finally
        {
            await ResetAsync();
        }
    }

    [Fact]
    public async Task SaveLimits_ValidatesEveryField()
    {
        var service = TestSettings.Create(database);

        var result = await service.SaveLimitsAsync(new SaveLimitsRequest(0, 5, "fr-FR", 101, null), ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.ValidationInvalid);
        var details = (IReadOnlyDictionary<string, string>)result.Details!;
        details["new_items_per_day"].ShouldBe(FieldErrorCodes.Invalid);
        details["max_reviews_per_day"].ShouldBe(FieldErrorCodes.Invalid);
        details["default_accent"].ShouldBe(FieldErrorCodes.Invalid);
        details["daily_corrections"].ShouldBe(FieldErrorCodes.Invalid);
        details["daily_conversation_messages"].ShouldBe(FieldErrorCodes.Required);
    }
}
