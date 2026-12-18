using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Study;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class ProgressServiceTests(TestDatabaseFixture database)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetTheme_DeducesEachItemStateFromItsWeakestCard()
    {
        var user = await LearnerAsync();
        var other = await LearnerAsync();
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var fresh = await ContentSamples.AddItemAsync(database, theme.Id, "a fresh", Ct);
        var unrated = await ContentSamples.AddItemAsync(database, theme.Id, "b unrated", Ct);
        var learning = await ContentSamples.AddItemAsync(database, theme.Id, "c learning", Ct);
        var acquired = await ContentSamples.AddItemAsync(database, theme.Id, "d acquired", Ct);
        var mastered = await ContentSamples.AddItemAsync(database, theme.Id, "e mastered", Ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "f draft", Ct, ContentStatus.PendingReview);
        await CardsAsync(user, unrated, null, 12);
        await CardsAsync(user, learning, 6.9, 40);
        await CardsAsync(user, acquired, 7, 29.9);
        // Une carte « écouter » jamais notée ne fait pas redescendre l'élément (spec revision-a-la-demande, A7).
        await CardsAsync(user, mastered, 30, 31, listen: true);
        await CardsAsync(other, fresh, 50, 50);

        var progress = (await Service(user).GetThemeAsync(theme.Id, Ct)).Data!;

        progress.Items.ShouldBe(
        [
            new ItemProgressDto(fresh.Id, MasteryState.New),
            new ItemProgressDto(unrated.Id, MasteryState.Learning),
            new ItemProgressDto(learning.Id, MasteryState.Learning),
            new ItemProgressDto(acquired.Id, MasteryState.Acquired),
            new ItemProgressDto(mastered.Id, MasteryState.Mastered),
        ]);
        progress.IsFocus.ShouldBeFalse();
    }

    [Fact]
    public async Task Focus_IsSetReplacedAndCleared_OnActiveThemesOnly()
    {
        var user = await LearnerAsync();
        var first = await ContentSamples.CreateThemeAsync(database, Ct);
        var second = await ContentSamples.CreateThemeAsync(database, Ct);
        var inactive = await ContentSamples.CreateThemeAsync(database, Ct, active: false);
        var service = Service(user);

        (await service.SetFocusAsync(new SetFocusRequest(first.Id, CefrLevel.A1), Ct)).Success.ShouldBeTrue();
        (await service.SetFocusAsync(new SetFocusRequest(second.Id, CefrLevel.B2), Ct)).Data.ShouldBe(new LearningFocusDto(second.Id, CefrLevel.B2));
        (await Service(user).GetThemeAsync(second.Id, Ct)).Data!.FocusLevel.ShouldBe(CefrLevel.B2);
        (await Service(user).GetThemeAsync(first.Id, Ct)).Data!.IsFocus.ShouldBeFalse();

        (await service.SetFocusAsync(new SetFocusRequest(inactive.Id, CefrLevel.A1), Ct)).ErrorCode.ShouldBe(ContentErrorCodes.NotFound);
        (await service.SetFocusAsync(new SetFocusRequest(Guid.NewGuid(), CefrLevel.A1), Ct)).ErrorCode.ShouldBe(ContentErrorCodes.NotFound);
        (await service.SetFocusAsync(new SetFocusRequest(first.Id, null), Ct)).ErrorCode.ShouldBe(StudyErrorCodes.InvalidRequest);
        (await Service(user).GetThemeAsync(inactive.Id, Ct)).ErrorCode.ShouldBe(ContentErrorCodes.NotFound);

        (await service.ClearFocusAsync(Ct)).Success.ShouldBeTrue();
        await using var context = database.CreateContext();
        (await context.LearningFocus.AnyAsync(f => f.UserId == user.Id, Ct)).ShouldBeFalse();
    }

    private async Task<User> LearnerAsync()
    {
        await using var context = database.CreateContext();
        return await AccountSamples.CreateUserAsync(context, Ct);
    }

    private async Task CardsAsync(User user, Item item, double? recognize, double? produce, bool listen = false)
    {
        await using var context = database.CreateContext();
        var cards = new List<(Skill, double?)> { (Skill.Recognize, recognize), (Skill.Produce, produce) };
        if (listen)
        {
            cards.Add((Skill.Listen, null));
        }

        foreach (var (skill, stability) in cards)
        {
            context.ReviewCards.Add(new ReviewCard
            {
                UserId = user.Id,
                ItemId = item.Id,
                Skill = skill,
                State = stability is null ? CardState.Learning : CardState.Review,
                Step = stability is null ? 0 : null,
                Stability = stability,
                Difficulty = stability is null ? null : 5,
                Due = DateTimeOffset.UtcNow,
                CreatedAt = DateTimeOffset.UtcNow,
            });
        }

        await context.SaveChangesAsync(Ct);
    }

    private ProgressService Service(User user)
        => new(database.CreateContext(), new TestActor(ActorType.User, user.Id), Options.Create(new LearningOptions()), TimeProvider.System);
}
