using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

public sealed class ContentSeedService(EnglishBridgeDataContext db) : IContentSeedService
{
    /// <summary>Domaines et thèmes du cahier des charges, dans l'ordre du parcours. Aucun contenu pédagogique.</summary>
    public static readonly IReadOnlyList<(string Domain, string[] Themes)> InitialStructure =
    [
        ("Fondamentaux", ["Alphabet", "Prononciation et sons de l'anglais", "Nombres et ordinaux", "Lecture de l'heure", "Jours, mois et saisons", "Couleurs"]),
        ("Vie quotidienne", ["Salutations", "Se présenter", "Famille et relations", "Maison", "Corps humain", "Matin, journée et soir", "Nourriture", "Vêtements", "Animaux", "Lieux et directions", "Outils numériques"]),
        ("Grammaire et conjugaison", ["Articles", "Pronoms", "Adjectifs", "Adverbes", "Prépositions", "Verbes modaux", "Présent", "Passé", "Futur", "Temps parfaits", "Comparatif et superlatif"]),
        ("Communication", ["Mener une conversation", "Poser des questions", "Donner son avis", "Raconter un événement", "Téléphoner", "Échanger au travail"]),
        ("Anglais professionnel", ["Informatique et développement", "Réunions", "E-mails professionnels", "Présentation de projet", "Entretien d'embauche"]),
        ("Faux amis et pièges", ["Mots trompeurs", "Tournures calquées sur le français", "Mes erreurs fréquentes"]),
    ];

    public async Task<bool> SeedAsync(CancellationToken ct)
    {
        // Les domaines supprimés comptent : un domaine renommé ou supprimé ne doit jamais revenir.
        if (await db.Domains.IgnoreQueryFilters().AnyAsync(ct))
        {
            return false;
        }

        for (var d = 0; d < InitialStructure.Count; d++)
        {
            var (name, themes) = InitialStructure[d];
            var domain = new Domain { Name = name, Position = d };
            for (var t = 0; t < themes.Length; t++)
            {
                domain.Themes.Add(new Theme { Name = themes[t], Position = t });
            }

            db.Domains.Add(domain);
        }

        await db.SaveChangesAsync(ct);
        return true;
    }
}
