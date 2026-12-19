using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Tests.Fixtures;

/// <summary>Réglages de la plateforme pour un service testé : ceux de la configuration donnée, tant que rien n'est enregistré.</summary>
public static class TestSettings
{
    public static PlatformSettingsService Create(TestDatabaseFixture database, LearningOptions? learning = null, ClaudeOptions? claude = null)
        => new(
            database.CreateContext(TestActor.Admin),
            TestActor.Admin,
            TimeProvider.System,
            Options.Create(learning ?? new LearningOptions()),
            Options.Create(claude ?? new ClaudeOptions()));
}
