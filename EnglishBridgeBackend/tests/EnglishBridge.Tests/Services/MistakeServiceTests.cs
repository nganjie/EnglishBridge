using EnglishBridge.Api.Services;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Mistakes;
using EnglishBridge.Models.Writing;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class MistakeServiceTests(TestDatabaseFixture database)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task List_GivesTheLearnersOwnTraps_MostFrequentFirst()
    {
        var user = await LearnerAsync();
        var other = await LearnerAsync();
        await AddAsync(user, "actually", "currently", 1, Now.AddDays(-1));
        await AddAsync(user, "I am agree", "I agree", 3, Now.AddDays(-5));
        await AddAsync(user, "since two years", "for two years", 1, Now);
        await AddAsync(other, "library", "bookshop", 4, Now);

        var traps = (await Service(user).ListAsync(Ct)).Data!;

        traps.Total.ShouldBe(3);
        traps.Mistakes.Select(m => m.Original).ShouldBe(["I am agree", "since two years", "actually"]);
    }

    [Fact]
    public async Task Dismiss_RemovesOnlyTheLearnersOwnTrap()
    {
        var user = await LearnerAsync();
        var other = await LearnerAsync();
        var mine = await AddAsync(user, "I am agree", "I agree", 1, Now);
        var theirs = await AddAsync(other, "I am agree", "I agree", 1, Now);

        (await Service(user).DismissAsync(theirs.Id, Ct)).ErrorCode.ShouldBe(MistakeErrorCodes.NotFound);
        (await Service(user).DismissAsync(mine.Id, Ct)).Success.ShouldBeTrue();

        (await Service(user).ListAsync(Ct)).Data!.Total.ShouldBe(0);
        (await Service(other).ListAsync(Ct)).Data!.Total.ShouldBe(1);
    }

    [Fact]
    public async Task Frequent_GroupsAllLearners_AndTellsWhetherAnItemCoversIt()
    {
        var original = ContentSamples.UniqueName("I am agree");
        var covered = ContentSamples.UniqueName("agree");
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        await ContentSamples.AddItemAsync(database, theme.Id, covered, Ct);
        var first = await LearnerAsync();
        var second = await LearnerAsync();
        await AddAsync(first, original, covered, 2, Now.AddDays(-2));
        await AddAsync(second, original.ToUpperInvariant(), covered, 1, Now);
        var rare = ContentSamples.UniqueName("eventually");
        await AddAsync(first, rare, "finally", 1, Now);

        var frequent = (await Service(first).FrequentAsync(100, Ct)).Data!;

        var top = frequent.Single(m => m.Correction == covered);
        top.Learners.ShouldBe(2);
        top.Occurrences.ShouldBe(3);
        top.Original.ShouldBe(original.ToUpperInvariant());
        top.LastSeenAt.ShouldBe(Now);
        top.Covered.ShouldBeTrue();
        frequent.Single(m => m.Original == rare).Covered.ShouldBeFalse();
        var list = frequent.ToList();
        list.IndexOf(top).ShouldBeLessThan(list.FindIndex(m => m.Original == rare));
        (await Service(first).FrequentAsync(1, Ct)).Data!.Count.ShouldBe(1);
    }

    private async Task<LearnerMistake> AddAsync(User user, string original, string correction, int occurrences, DateTimeOffset at)
    {
        await using var context = database.CreateContext();
        var mistake = new LearnerMistake
        {
            UserId = user.Id,
            Original = original,
            Correction = correction,
            NormalizedOriginal = EnglishBridge.Entities.Extensions.TextNormalization.Normalize(original),
            NormalizedCorrection = EnglishBridge.Entities.Extensions.TextNormalization.Normalize(correction),
            Explanation = "Explication.",
            Category = MistakeCategory.Grammar,
            Source = MistakeSource.Conversation,
            Occurrences = occurrences,
            FirstSeenAt = at,
            LastSeenAt = at,
        };
        context.LearnerMistakes.Add(mistake);
        await context.SaveChangesAsync(Ct);
        return mistake;
    }

    private async Task<User> LearnerAsync()
    {
        await using var context = database.CreateContext();
        return await AccountSamples.CreateUserAsync(context, Ct);
    }

    private MistakeService Service(User user) => new(database.CreateContext(), new TestActor(ActorType.User, user.Id));
}
