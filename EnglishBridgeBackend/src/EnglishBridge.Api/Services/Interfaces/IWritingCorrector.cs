using EnglishBridge.Models.Content;
using EnglishBridge.Models.Writing;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Correction d'une rédaction par l'IA (spec dictee-ecriture, DE6).</summary>
public interface IWritingCorrector
{
    /// <summary>Null si l'IA n'a pas pu corriger (panne, refus, réponse illisible).</summary>
    Task<WritingCorrection?> CorrectAsync(string topic, string text, CefrLevel level, CancellationToken ct);
}
