using EnglishBridge.Models.Content;
using EnglishBridge.Models.Tests;

namespace EnglishBridge.Entities.Data;

/// <summary>Un passage de test ou de mini-quiz : instantané des questions, réponses et note.</summary>
public sealed class TestResult : EntityBase
{
    public Guid UserId { get; init; }

    public TestKind Kind { get; init; }

    /// <summary>Test de fin de thème : thème et niveau évalués.</summary>
    public Guid? ThemeId { get; init; }

    public CefrLevel? Level { get; init; }

    public List<TestQuestion> Questions { get; set; } = [];

    /// <summary>Réponse donnée à chaque question, dans l'ordre ; null tant qu'elle n'a pas de réponse.</summary>
    public List<string?> Answers { get; set; } = [];

    /// <summary>Pourcentage de bonnes réponses ; null tant que le passage n'est pas terminé, ou s'il a été passé.</summary>
    public int? Score { get; set; }

    public bool Passed { get; set; }

    public DateTimeOffset StartedAt { get; init; }

    public DateTimeOffset? CompletedAt { get; set; }
}
