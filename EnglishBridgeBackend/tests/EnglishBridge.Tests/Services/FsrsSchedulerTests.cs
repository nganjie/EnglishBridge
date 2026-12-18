using System.Text.Json;
using EnglishBridge.Api.Services;
using EnglishBridge.Models.Study;

namespace EnglishBridge.Tests.Services;

/// <summary>
/// Compare le portage C# aux valeurs produites par py-fsrs 6.3.4 (Fsrs/generate_reference.py).
/// </summary>
public sealed class FsrsSchedulerTests
{
    private const double Tolerance = 1e-6;

    private static readonly JsonDocument Reference =
        JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fsrs", "fsrs-reference.json")));

    private readonly FsrsScheduler scheduler = new();

    public static TheoryData<string> Sequences()
    {
        var data = new TheoryData<string>();
        foreach (var sequence in Reference.RootElement.GetProperty("sequences").EnumerateObject())
        {
            data.Add(sequence.Name);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Sequences))]
    public void Review_MatchesPyFsrs(string sequence)
    {
        var card = FsrsCard.New(Date(Reference.RootElement.GetProperty("start")));

        var number = 0;
        foreach (var review in Reference.RootElement.GetProperty("sequences").GetProperty(sequence).EnumerateArray())
        {
            number++;
            var now = Date(review.GetProperty("reviewed_at"));
            var rating = Enum.Parse<ReviewRating>(review.GetProperty("rating").GetString()!);

            var intervals = scheduler.PreviewIntervals(card, now);
            foreach (var expected in review.GetProperty("intervals").EnumerateObject())
            {
                intervals[Enum.Parse<ReviewRating>(expected.Name)].TotalSeconds
                    .ShouldBe(expected.Value.GetDouble(), 1, $"{sequence} n°{number} : intervalle {expected.Name}");
            }

            card = scheduler.Review(card, rating, now);

            var after = review.GetProperty("after");
            var context = $"{sequence} n°{number} ({rating})";
            card.State.ToString().ShouldBe(after.GetProperty("state").GetString(), context);
            card.Step.ShouldBe(after.GetProperty("step").ValueKind == JsonValueKind.Null ? null : after.GetProperty("step").GetInt32(), context);
            card.Stability!.Value.ShouldBe(after.GetProperty("stability").GetDouble(), Tolerance, context);
            card.Difficulty!.Value.ShouldBe(after.GetProperty("difficulty").GetDouble(), Tolerance, context);
            card.Due.ShouldBe(Date(after.GetProperty("due")), TimeSpan.FromSeconds(1), context);
            card.LastReview.ShouldBe(now, context);
        }
    }

    [Fact]
    public void Review_NewCard_GoodStartsTheSecondLearningStep()
    {
        var now = new DateTimeOffset(2026, 1, 5, 8, 0, 0, TimeSpan.Zero);

        var card = scheduler.Review(FsrsCard.New(now), ReviewRating.Good, now);

        card.State.ShouldBe(CardState.Learning);
        card.Step.ShouldBe(1);
        card.Due.ShouldBe(now.AddMinutes(10));
    }

    [Fact]
    public void Review_NonUtcTime_UsesTheSameInstant()
    {
        var utc = new DateTimeOffset(2026, 1, 5, 8, 0, 0, TimeSpan.Zero);

        var card = scheduler.Review(FsrsCard.New(utc), ReviewRating.Easy, utc.ToOffset(TimeSpan.FromHours(1)));

        card.Due.UtcDateTime.ShouldBe(scheduler.Review(FsrsCard.New(utc), ReviewRating.Easy, utc).Due.UtcDateTime);
    }

    private static DateTimeOffset Date(JsonElement value) => DateTimeOffset.Parse(value.GetString()!, System.Globalization.CultureInfo.InvariantCulture);
}
