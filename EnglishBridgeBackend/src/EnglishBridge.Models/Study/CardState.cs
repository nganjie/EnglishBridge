namespace EnglishBridge.Models.Study;

/// <summary>État FSRS d'une carte de révision.</summary>
public enum CardState
{
    /// <summary>Étapes d'apprentissage (1 min, 10 min) avant le premier intervalle en jours.</summary>
    Learning,

    /// <summary>Intervalles en jours.</summary>
    Review,

    /// <summary>Carte oubliée, en étape de réapprentissage (10 min).</summary>
    Relearning,
}
