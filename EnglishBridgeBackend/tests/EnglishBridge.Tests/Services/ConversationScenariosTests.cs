using EnglishBridge.Api.Services;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Tests.Services;

public sealed class ConversationScenariosTests
{
    [Fact]
    public void EachLevel_HasFourScenarios_WithUniqueIds()
    {
        foreach (var level in Enum.GetValues<CefrLevel>())
        {
            ConversationScenarios.For(level).Count.ShouldBe(4);
        }

        ConversationScenarios.All.Select(s => s.Id).ShouldBeUnique();
        ConversationScenarios.All.ShouldAllBe(s => s.Opening.Length > 0 && s.Role.Length > 0 && s.Title.Length > 0);
        ConversationScenarios.Find("b2-1")!.Level.ShouldBe(CefrLevel.B2);
        ConversationScenarios.Find("zz").ShouldBeNull();
    }
}
