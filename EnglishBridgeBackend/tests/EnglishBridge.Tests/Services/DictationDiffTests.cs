using EnglishBridge.Api.Services;
using EnglishBridge.Models.Writing;

namespace EnglishBridge.Tests.Services;

public sealed class DictationDiffTests
{
    [Theory]
    [InlineData("I'm hungry.", "i am hungry")]
    [InlineData("She doesn't like coffee.", "She does not like coffee")]
    [InlineData("Where is the station?", "  where is   the station ")]
    public void Compare_ToleratesCasePunctuationAndContractions(string sentence, string answer)
    {
        var (correct, expected, given) = DictationDiff.Compare(sentence, answer);

        correct.ShouldBeTrue();
        expected.ShouldAllBe(w => w.Status == DictationWordStatus.Ok);
        given.ShouldAllBe(w => w.Status == DictationWordStatus.Ok);
    }

    [Fact]
    public void Compare_FlagsMissingAndExtraWords()
    {
        var (correct, expected, given) = DictationDiff.Compare("I would like a cup of tea.", "I like a cop of tea please");

        correct.ShouldBeFalse();
        expected.Select(w => (w.Text, w.Status)).ShouldBe(
        [
            ("I", DictationWordStatus.Ok),
            ("would", DictationWordStatus.Missing),
            ("like", DictationWordStatus.Ok),
            ("a", DictationWordStatus.Ok),
            ("cup", DictationWordStatus.Missing),
            ("of", DictationWordStatus.Ok),
            ("tea.", DictationWordStatus.Ok),
        ]);
        given.Where(w => w.Status == DictationWordStatus.Extra).Select(w => w.Text).ShouldBe(["cop", "please"]);
    }

    [Fact]
    public void Compare_EmptyAnswerIsWrong()
    {
        var (correct, expected, given) = DictationDiff.Compare("Good morning.", null);

        correct.ShouldBeFalse();
        expected.ShouldAllBe(w => w.Status == DictationWordStatus.Missing);
        given.ShouldBeEmpty();
    }
}
