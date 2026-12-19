using EnglishBridge.Api.Services;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Tests.Services;

public sealed class WritingPromptsTests
{
    [Fact]
    public void All_HasFiveUniquePromptsPerLevel_WithASensibleLength()
    {
        WritingPrompts.All.Select(p => p.Id).ShouldBeUnique();
        foreach (var level in Enum.GetValues<CefrLevel>())
        {
            WritingPrompts.For(level).Count.ShouldBe(5);
        }

        WritingPrompts.All.ShouldAllBe(p => p.MinWords >= WritingService.MinWords && p.MaxWords <= WritingService.MaxWords && p.MinWords < p.MaxWords);
        WritingPrompts.Find("b1-3")!.Level.ShouldBe(CefrLevel.B1);
        WritingPrompts.Find("z9-9").ShouldBeNull();
    }
}
