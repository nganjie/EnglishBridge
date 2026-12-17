using EnglishBridge.Entities.Extensions;

namespace EnglishBridge.Tests.Services;

public sealed class TextNormalizationTests
{
    [Theory]
    [InlineData("Mother", "mother")]
    [InlineData("  make   a decision ", "make a decision")]
    [InlineData("I’m looking  forward to…", "i'm looking forward to")]
    [InlineData("It's", "it's")]
    [InlineData("its", "its")]
    [InlineData("well-known", "well known")]
    [InlineData("Hello, world!", "hello world")]
    [InlineData("café", "café")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Normalize_ReturnsComparableForm(string? input, string expected)
        => TextNormalization.Normalize(input).ShouldBe(expected);

    [Fact]
    public void Normalize_TypographicAndStraightApostrophes_AreEqual()
        => TextNormalization.Normalize("don’t").ShouldBe(TextNormalization.Normalize("don't"));
}
