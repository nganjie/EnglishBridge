using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Study;

namespace EnglishBridge.Api.Services;

/// <summary>
/// Portage fidèle de <c>fsrs.Scheduler.review_card</c> (py-fsrs 6.3.4), réglages par défaut, sans aléa d'espacement.
/// Toute modification doit garder les tests de référence verts (tests/EnglishBridge.Tests/Fsrs).
/// </summary>
public sealed class FsrsScheduler : IFsrsScheduler
{
    private const double StabilityMin = 0.001;
    private const double MinDifficulty = 1.0;
    private const double MaxDifficulty = 10.0;
    private const double DesiredRetention = 0.9;
    private const int MaximumInterval = 36500;

    // Paramètres FSRS-6 par défaut de py-fsrs 6.3.4.
    private static readonly double[] W =
    [
        0.212, 1.2931, 2.3065, 8.2956, 6.4133, 0.8334, 3.0194, 0.001, 1.8722, 0.1666, 0.796,
        1.4835, 0.0614, 0.2629, 1.6483, 0.6014, 1.8729, 0.5425, 0.0912, 0.0658, 0.1542,
    ];

    private static readonly TimeSpan[] LearningSteps = [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(10)];
    private static readonly TimeSpan[] RelearningSteps = [TimeSpan.FromMinutes(10)];

    private static readonly double Decay = -W[20];
    private static readonly double Factor = Math.Pow(0.9, 1 / Decay) - 1;

    public IReadOnlyDictionary<ReviewRating, TimeSpan> PreviewIntervals(FsrsCard card, DateTimeOffset now)
        => Enum.GetValues<ReviewRating>().ToDictionary(r => r, r => Review(card, r, now).Due - now);

    public FsrsCard Review(FsrsCard card, ReviewRating rating, DateTimeOffset now)
    {
        now = now.ToUniversalTime();
        var r = (int)rating;
        int? elapsedDays = card.LastReview is { } last ? (int)Math.Floor((now - last).TotalDays) : null;
        var sameDay = elapsedDays is < 1;
        var state = card.State;
        var step = card.Step;
        double stability;
        double difficulty;
        TimeSpan interval;

        switch (state)
        {
            case CardState.Learning:
            case CardState.Relearning:
            {
                if (card.Stability is null || card.Difficulty is null)
                {
                    stability = InitialStability(r);
                    difficulty = ClampDifficulty(InitialDifficulty(r));
                }
                else if (sameDay)
                {
                    stability = ShortTermStability(card.Stability.Value, r);
                    difficulty = NextDifficulty(card.Difficulty.Value, r);
                }
                else
                {
                    stability = NextStability(card.Difficulty.Value, card.Stability.Value, Retrievability(card, now), r);
                    difficulty = NextDifficulty(card.Difficulty.Value, r);
                }

                var steps = state == CardState.Learning ? LearningSteps : RelearningSteps;
                var current = step ?? 0;
                if (steps.Length == 0 || (current >= steps.Length && rating != ReviewRating.Again))
                {
                    (state, step, interval) = (CardState.Review, null, Days(stability));
                    break;
                }

                switch (rating)
                {
                    case ReviewRating.Again:
                        step = 0;
                        interval = steps[0];
                        break;
                    case ReviewRating.Hard:
                        interval = current == 0
                            ? steps.Length == 1 ? steps[0] * 1.5 : (steps[0] + steps[1]) / 2.0
                            : steps[current];
                        break;
                    case ReviewRating.Good when current + 1 == steps.Length:
                        (state, step, interval) = (CardState.Review, null, Days(stability));
                        break;
                    case ReviewRating.Good:
                        step = current + 1;
                        interval = steps[current + 1];
                        break;
                    default:
                        (state, step, interval) = (CardState.Review, null, Days(stability));
                        break;
                }

                break;
            }

            case CardState.Review:
            {
                var s = card.Stability ?? throw new InvalidOperationException("Carte en Review sans stabilité.");
                var d = card.Difficulty ?? throw new InvalidOperationException("Carte en Review sans difficulté.");
                stability = sameDay ? ShortTermStability(s, r) : NextStability(d, s, Retrievability(card, now), r);
                difficulty = NextDifficulty(d, r);

                if (rating == ReviewRating.Again && RelearningSteps.Length > 0)
                {
                    (state, step, interval) = (CardState.Relearning, 0, RelearningSteps[0]);
                }
                else
                {
                    interval = Days(stability);
                }

                break;
            }

            default:
                throw new ArgumentOutOfRangeException(nameof(card), card.State, "État de carte inconnu.");
        }

        return new FsrsCard(state, step, stability, difficulty, now + interval, now);
    }

    private static double Retrievability(FsrsCard card, DateTimeOffset now)
    {
        if (card.LastReview is null || card.Stability is null)
        {
            return 0;
        }

        var elapsed = Math.Max(0, Math.Floor((now - card.LastReview.Value).TotalDays));
        return Math.Pow(1 + (Factor * elapsed / card.Stability.Value), Decay);
    }

    private static double InitialStability(int rating) => Math.Max(W[rating - 1], StabilityMin);

    private static double InitialDifficulty(int rating) => W[4] - Math.Pow(Math.E, W[5] * (rating - 1)) + 1;

    private static double ClampDifficulty(double difficulty) => Math.Min(Math.Max(difficulty, MinDifficulty), MaxDifficulty);

    private static TimeSpan Days(double stability)
    {
        var interval = stability / Factor * (Math.Pow(DesiredRetention, 1 / Decay) - 1);

        // round() de Python arrondit au pair, comme Math.Round par défaut.
        var days = Math.Min(Math.Max((int)Math.Round(interval), 1), MaximumInterval);
        return TimeSpan.FromDays(days);
    }

    private static double ShortTermStability(double stability, int rating)
    {
        var increase = Math.Pow(Math.E, W[17] * (rating - 3 + W[18])) * Math.Pow(stability, -W[19]);
        if (rating >= (int)ReviewRating.Hard)
        {
            increase = Math.Max(increase, 1.0);
        }

        return Math.Max(stability * increase, StabilityMin);
    }

    private static double NextDifficulty(double difficulty, int rating)
    {
        var delta = -(W[6] * (rating - 3));
        var damped = difficulty + ((10.0 - difficulty) * delta / 9.0);
        var reverted = (W[7] * InitialDifficulty((int)ReviewRating.Easy)) + ((1 - W[7]) * damped);
        return ClampDifficulty(reverted);
    }

    private static double NextStability(double difficulty, double stability, double retrievability, int rating)
    {
        double next;
        if (rating == (int)ReviewRating.Again)
        {
            var longTerm = W[11] * Math.Pow(difficulty, -W[12]) * (Math.Pow(stability + 1, W[13]) - 1)
                * Math.Pow(Math.E, (1 - retrievability) * W[14]);
            var shortTerm = stability / Math.Pow(Math.E, W[17] * W[18]);
            next = Math.Min(longTerm, shortTerm);
        }
        else
        {
            var hardPenalty = rating == (int)ReviewRating.Hard ? W[15] : 1;
            var easyBonus = rating == (int)ReviewRating.Easy ? W[16] : 1;
            next = stability * (1 + (Math.Pow(Math.E, W[8]) * (11 - difficulty) * Math.Pow(stability, -W[9])
                * (Math.Pow(Math.E, (1 - retrievability) * W[10]) - 1) * hardPenalty * easyBonus));
        }

        return Math.Max(next, StabilityMin);
    }
}
