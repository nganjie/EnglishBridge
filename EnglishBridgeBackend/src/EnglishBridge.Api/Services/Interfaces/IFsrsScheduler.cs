using EnglishBridge.Models.Study;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Planificateur FSRS-6 (spec revision-fsrs, R1). Pur : ni base, ni horloge, ni aléa.</summary>
public interface IFsrsScheduler
{
    /// <summary>Applique une note donnée à <paramref name="now"/> et renvoie le nouvel état de la carte.</summary>
    FsrsCard Review(FsrsCard card, ReviewRating rating, DateTimeOffset now);

    /// <summary>Intervalle avant la prochaine échéance pour chacune des quatre notes (affiché sous les boutons).</summary>
    IReadOnlyDictionary<ReviewRating, TimeSpan> PreviewIntervals(FsrsCard card, DateTimeOffset now);
}
