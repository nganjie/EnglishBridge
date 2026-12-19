using EnglishBridge.Models.Content;
using EnglishBridge.Models.Conversations;
using EnglishBridge.Models.Mistakes;
using EnglishBridge.Models.Study;
using EnglishBridge.Models.Tests;
using EnglishBridge.Models.Writing;

namespace EnglishBridge.Models.Export;

/// <summary>Toutes les données d'un apprenant, lisibles et sans identifiant interne (spec export, EX4).</summary>
public sealed record LearnerExport(
    DateTimeOffset ExportedAt,
    ExportedProfile Profile,
    IReadOnlyList<ExportedCard> Cards,
    IReadOnlyList<ExportedTest> Tests,
    IReadOnlyList<ExportedWriting> Writings,
    IReadOnlyList<ExportedConversation> Conversations,
    IReadOnlyList<ExportedMistake> Mistakes,
    IReadOnlyList<ExportedSavedWord> SavedWords);

public sealed record ExportedProfile(string Email, string DisplayName, CefrLevel StartingLevel, DateTimeOffset CreatedAt);

/// <summary>Carte de révision : l'élément par son texte, la compétence et l'état de la révision espacée.</summary>
public sealed record ExportedCard(
    string English,
    string French,
    string Theme,
    CefrLevel Level,
    Skill Skill,
    CardState State,
    DateTimeOffset Due,
    DateTimeOffset? LastReview,
    int Reps,
    int Lapses);

public sealed record ExportedTest(TestKind Kind, string? Theme, CefrLevel? Level, int? Score, bool Passed, DateTimeOffset StartedAt, DateTimeOffset? CompletedAt);

public sealed record ExportedWriting(string Topic, string Text, int WordCount, WritingCorrection Correction, DateTimeOffset CreatedAt);

public sealed record ExportedConversation(string ScenarioId, CefrLevel Level, DateTimeOffset StartedAt, bool Ended, IReadOnlyList<ConversationMessage> Messages);

public sealed record ExportedMistake(string Original, string Correction, string Explanation, MistakeCategory? Category, MistakeSource Source, int Occurrences, DateTimeOffset LastSeenAt);

public sealed record ExportedSavedWord(string Word, string Sentence, string? Item, DateTimeOffset CreatedAt);
