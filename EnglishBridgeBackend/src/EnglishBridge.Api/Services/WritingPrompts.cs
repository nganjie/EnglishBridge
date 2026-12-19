using EnglishBridge.Models.Content;
using EnglishBridge.Models.Writing;

namespace EnglishBridge.Api.Services;

/// <summary>Sujets de rédaction proposés : cinq par niveau, avec une longueur conseillée (spec dictee-ecriture, DE5). Pur.</summary>
public static class WritingPrompts
{
    public static readonly IReadOnlyList<WritingPromptDto> All =
    [
        P("a1-1", CefrLevel.A1, "Te présenter", "Écris quelques phrases pour te présenter : ton prénom, ton âge, ta ville, ton travail ou tes études.", 20, 60),
        P("a1-2", CefrLevel.A1, "Ta famille", "Présente les membres de ta famille : leur prénom, leur âge et ce qu'ils aiment.", 20, 60),
        P("a1-3", CefrLevel.A1, "Ta journée", "Raconte une journée habituelle : à quelle heure tu te lèves, ce que tu manges, ce que tu fais le soir.", 20, 60),
        P("a1-4", CefrLevel.A1, "Ta maison", "Décris ton logement : les pièces, les meubles, ce que tu préfères.", 20, 60),
        P("a1-5", CefrLevel.A1, "Ton plat préféré", "Dis quel est ton plat préféré, ce qu'il contient et quand tu le manges.", 20, 60),

        P("a2-1", CefrLevel.A2, "Ton dernier week-end", "Raconte ce que tu as fait le week-end dernier, avec qui et ce que tu en as pensé.", 40, 100),
        P("a2-2", CefrLevel.A2, "Un message à un ami", "Écris un message à un ami pour l'inviter à une sortie : le lieu, le jour, l'heure et l'activité.", 40, 100),
        P("a2-3", CefrLevel.A2, "Tes dernières vacances", "Décris tes dernières vacances : où tu es allé, comment, ce que tu as vu et aimé.", 40, 100),
        P("a2-4", CefrLevel.A2, "Ta ville", "Présente ta ville à un touriste : ce qu'il faut voir, où manger, comment se déplacer.", 40, 100),
        P("a2-5", CefrLevel.A2, "Tes projets", "Explique ce que tu vas faire le mois prochain et pourquoi.", 40, 100),

        P("b1-1", CefrLevel.B1, "Apprendre l'anglais", "Explique pourquoi tu apprends l'anglais, ce qui est difficile pour toi et comment tu progresses.", 80, 160),
        P("b1-2", CefrLevel.B1, "Une expérience marquante", "Raconte une expérience qui t'a marqué et ce que tu en as appris.", 80, 160),
        P("b1-3", CefrLevel.B1, "Réclamation", "Écris un e-mail à un magasin en ligne : ta commande est arrivée abîmée. Explique le problème et ce que tu attends.", 80, 160),
        P("b1-4", CefrLevel.B1, "Ville ou campagne", "Préfères-tu vivre en ville ou à la campagne ? Donne tes raisons avec des exemples.", 80, 160),
        P("b1-5", CefrLevel.B1, "Un livre ou un film", "Présente un livre ou un film que tu as aimé et donne envie de le découvrir.", 80, 160),

        P("b2-1", CefrLevel.B2, "Le télétravail", "Le télétravail : avantages et inconvénients. Donne ton avis argumenté.", 140, 250),
        P("b2-2", CefrLevel.B2, "Lettre de motivation", "Écris une courte lettre de motivation pour un poste qui te plairait.", 140, 250),
        P("b2-3", CefrLevel.B2, "Les réseaux sociaux", "Les réseaux sociaux rapprochent-ils ou éloignent-ils les gens ? Argumente.", 140, 250),
        P("b2-4", CefrLevel.B2, "Un problème de ta ville", "Décris un problème de ta ville ou de ton quartier et propose des solutions.", 140, 250),
        P("b2-5", CefrLevel.B2, "Un souvenir d'école", "Raconte un souvenir d'école et ce qu'il dit du système éducatif.", 140, 250),

        P("c1-1", CefrLevel.C1, "L'intelligence artificielle", "Quelle place l'intelligence artificielle devrait-elle prendre dans l'éducation ? Développe une argumentation nuancée.", 180, 300),
        P("c1-2", CefrLevel.C1, "Proposition au travail", "Rédige une note à ta direction pour proposer un changement dans ton organisation de travail, avec arguments et risques.", 180, 300),
        P("c1-3", CefrLevel.C1, "Tourisme de masse", "Le tourisme de masse : faut-il limiter l'accès à certains lieux ? Pèse le pour et le contre.", 180, 300),
        P("c1-4", CefrLevel.C1, "Critique", "Écris la critique d'une œuvre (livre, film, exposition) en analysant ses forces et ses faiblesses.", 180, 300),
        P("c1-5", CefrLevel.C1, "Réussite", "Qu'est-ce que « réussir sa vie » ? Confronte plusieurs points de vue.", 180, 300),

        P("c2-1", CefrLevel.C2, "Langue et identité", "Dans quelle mesure la langue que l'on parle façonne-t-elle la manière de penser ? Essai argumenté.", 200, 300),
        P("c2-2", CefrLevel.C2, "Éditorial", "Rédige l'éditorial d'un journal sur un sujet d'actualité de ton choix, avec un ton engagé mais rigoureux.", 200, 300),
        P("c2-3", CefrLevel.C2, "Progrès et liberté", "Le progrès technique augmente-t-il notre liberté ? Essai nuancé, exemples à l'appui.", 200, 300),
        P("c2-4", CefrLevel.C2, "Discours", "Écris le discours d'ouverture d'une conférence sur l'avenir du travail.", 200, 300),
        P("c2-5", CefrLevel.C2, "Récit littéraire", "Écris le début d'une nouvelle, avec un style travaillé et une atmosphère marquée.", 200, 300),
    ];

    public static WritingPromptDto? Find(string id) => All.FirstOrDefault(p => p.Id == id);

    public static IReadOnlyList<WritingPromptDto> For(CefrLevel level) => All.Where(p => p.Level == level).ToList();

    private static WritingPromptDto P(string id, CefrLevel level, string title, string instructions, int min, int max)
        => new(id, level, title, instructions, min, max);
}
