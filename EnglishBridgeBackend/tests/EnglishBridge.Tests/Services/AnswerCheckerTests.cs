using EnglishBridge.Api.Services;

namespace EnglishBridge.Tests.Services;

public sealed class AnswerCheckerTests
{
    private readonly AnswerChecker checker = new();

    [Theory]
    [InlineData("Good morning", "good morning")]
    [InlineData("Good morning", "  GOOD   Morning  ")]
    [InlineData("How are you?", "how are you")]
    [InlineData("Hello!", "hello.")]
    [InlineData("I'm hungry", "I’m hungry")]
    [InlineData("I'm hungry", "I am hungry")]
    [InlineData("I am hungry", "I'm hungry")]
    [InlineData("I don't know", "I do not know")]
    [InlineData("It's late", "it is late")]
    [InlineData("I can't swim", "I cannot swim")]
    [InlineData("I can't swim", "I can not swim")]
    [InlineData("We won't go", "we will not go")]
    [InlineData("They're here", "they are here")]
    [InlineData("You'll see", "you will see")]
    [InlineData("an apple", "apple")]
    [InlineData("apple", "an apple")]
    [InlineData("the sun", "sun")]
    [InlineData("to eat", "eat")]
    [InlineData("color / colour", "colour")]
    [InlineData("color / colour", "Color")]
    [InlineData("well-known", "well known")]
    [InlineData("café", "cafe")]
    public void IsCorrect_AcceptsEquivalentAnswers(string expected, string answer)
        => checker.IsCorrect(answer, expected).ShouldBeTrue();

    [Theory]
    [InlineData("Good morning", "good evening")]
    [InlineData("apple", "apples")]
    [InlineData("an apple", "a pear")]
    [InlineData("I'm hungry", "I was hungry")]
    [InlineData("the end of the day", "end of day")]
    [InlineData("John's car", "John is car")]
    [InlineData("hello", "")]
    [InlineData("hello", "   ")]
    [InlineData("hello", "!!!")]
    public void IsCorrect_RefusesOtherAnswers(string expected, string answer)
        => checker.IsCorrect(answer, expected).ShouldBeFalse();
}
