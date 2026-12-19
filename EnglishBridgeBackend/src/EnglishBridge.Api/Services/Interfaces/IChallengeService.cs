using EnglishBridge.Models;
using EnglishBridge.Models.Challenges;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Défis hebdomadaires de l'apprenant connecté (spec defis-hebdomadaires).</summary>
public interface IChallengeService
{
    /// <summary><paramref name="timeZone"/> : fuseau IANA du navigateur ; la semaine va du lundi au dimanche.</summary>
    Task<ApiResponse<WeeklyChallengesDto>> GetAsync(string? timeZone, CancellationToken ct);
}
