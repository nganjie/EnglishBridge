using System.Text.Json;
using Anthropic.Helpers;
using EnglishBridge.Api.Services;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Tests.Services;

public sealed class ClaudeConversationPartnerTests
{
    [Fact]
    public void Schema_UsesTheNamesGivenInThePrompt()
    {
        var schema = JsonSerializer.Serialize(StructuredOutput.CreateBetaJsonFormat<ClaudePartnerReply>());

        foreach (var name in new[] { "reply", "corrections", "original", "correction", "explanation" })
        {
            schema.ShouldContain($"\"{name}\"");
        }
    }

    [Fact]
    public void ToReply_TrimsAndDropsIncompleteCorrections()
    {
        var reply = ClaudeConversationPartner.ToReply(new ClaudePartnerReply
        {
            Reply = " Nice to meet you! ",
            Corrections =
            [
                new() { Original = "I am agree", Correction = " I agree ", Explanation = "« agree » est un verbe." },
                new() { Original = "", Correction = "x" },
            ],
        })!;

        reply.Reply.ShouldBe("Nice to meet you!");
        reply.Corrections.ShouldHaveSingleItem().Correction.ShouldBe("I agree");
        ClaudeConversationPartner.ToReply(new ClaudePartnerReply { Reply = " " }).ShouldBeNull();
        ClaudeConversationPartner.ToReply(null).ShouldBeNull();
    }

    [Fact]
    public void SystemPrompt_GivesTheRoleAndLevel_AndAsksToCloseOnTheLastTurn()
    {
        var scenario = ConversationScenarios.Find("a2-1")!;

        var prompt = ClaudeConversationPartner.SystemPrompt(scenario, CefrLevel.A2, closing: false);

        prompt.ShouldContain(scenario.Role);
        prompt.ShouldContain("level A2");
        prompt.ShouldNotContain("last exchange");
        ClaudeConversationPartner.SystemPrompt(scenario, CefrLevel.A2, closing: true).ShouldContain("last exchange");
    }
}
