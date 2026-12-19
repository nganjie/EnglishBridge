using EnglishBridge.Models.Content;
using EnglishBridge.Models.Conversations;

namespace EnglishBridge.Api.Services;

/// <summary>Situations de conversation, 4 par niveau (spec conversations-ia, CI2).</summary>
public static class ConversationScenarios
{
    public static IReadOnlyList<ConversationScenario> All { get; } =
    [
        new("a1-1", CefrLevel.A1, "Se présenter", "Tu rencontres un nouveau voisin dans l'escalier.",
            "a friendly new neighbour who just moved in next door", "Hi! I'm Sam, I just moved in next door. What's your name?"),
        new("a1-2", CefrLevel.A1, "Au café", "Tu commandes une boisson et quelque chose à manger.",
            "a waiter in a small café", "Hello, welcome! What would you like to drink?"),
        new("a1-3", CefrLevel.A1, "Ta famille", "Un collègue te pose des questions sur ta famille.",
            "a curious and kind colleague", "Do you have a big family?"),
        new("a1-4", CefrLevel.A1, "Faire des courses", "Tu cherches des fruits au marché.",
            "a fruit seller at a market", "Good morning! What are you looking for today?"),

        new("a2-1", CefrLevel.A2, "Demander son chemin", "Tu es perdu en ville et tu cherches la gare.",
            "a helpful local in the street", "You look a bit lost. Can I help you?"),
        new("a2-2", CefrLevel.A2, "Réserver une chambre", "Tu appelles un hôtel pour réserver deux nuits.",
            "a hotel receptionist on the phone", "Good afternoon, Seaside Hotel. How can I help you?"),
        new("a2-3", CefrLevel.A2, "Ton week-end", "Un ami te demande ce que tu as fait le week-end dernier.",
            "a friend chatting on Monday morning", "Hey! How was your weekend? Did you do anything fun?"),
        new("a2-4", CefrLevel.A2, "Chez le médecin", "Tu expliques au médecin ce qui ne va pas.",
            "a calm family doctor", "Hello, please sit down. What seems to be the problem?"),

        new("b1-1", CefrLevel.B1, "Un problème au restaurant", "Ton plat n'est pas celui que tu as commandé.",
            "a restaurant manager who wants to keep customers happy", "Good evening. I heard there's a problem with your meal?"),
        new("b1-2", CefrLevel.B1, "Projets de voyage", "Tu prépares un voyage avec un ami et vous choisissez une destination.",
            "a friend who loves travelling but has a small budget", "So, where should we go this summer? I've got about two weeks."),
        new("b1-3", CefrLevel.B1, "Rendre un article", "Tu rapportes un appareil défectueux au magasin.",
            "a shop assistant at an electronics store", "Hi there, how can I help you today?"),
        new("b1-4", CefrLevel.B1, "Ton travail", "Une personne rencontrée à une fête t'interroge sur ton métier.",
            "an interested guest at a party", "So, what do you do for a living?"),

        new("b2-1", CefrLevel.B2, "Entretien d'embauche", "Tu passes un entretien pour un poste qui te plaît.",
            "a recruiter conducting a job interview", "Thanks for coming in today. Could you start by telling me a little about yourself?"),
        new("b2-2", CefrLevel.B2, "Négocier un loyer", "Tu discutes du loyer d'un appartement avec le propriétaire.",
            "a landlord who is open to negotiation but protects his interests", "So, you've seen the flat. What do you think?"),
        new("b2-3", CefrLevel.B2, "Débat : le télétravail", "Un collègue pense que le télétravail nuit à l'équipe.",
            "a colleague who believes remote work harms team spirit, ready to debate politely", "Honestly, I think working from home is killing our team spirit. Don't you agree?"),
        new("b2-4", CefrLevel.B2, "Réclamation", "Ton colis n'est jamais arrivé et tu appelles le service client.",
            "a customer service agent for a delivery company", "Thank you for calling. Can I have your order number, please?"),

        new("c1-1", CefrLevel.C1, "Présenter un projet", "Tu présentes un projet à un investisseur sceptique.",
            "a sceptical investor asking probing questions", "I've got ten minutes. Convince me your project is worth my money."),
        new("c1-2", CefrLevel.C1, "Désaccord avec un manager", "Tu n'es pas d'accord avec une décision de ton responsable.",
            "a manager who made a decision the employee disagrees with", "You wanted to talk about the new deadline?"),
        new("c1-3", CefrLevel.C1, "Actualité", "Tu discutes d'un sujet de société avec un journaliste.",
            "a journalist interviewing people about the impact of social media on democracy", "In your view, has social media been good or bad for democracy?"),
        new("c1-4", CefrLevel.C1, "Conseil d'ami", "Un ami hésite à quitter un emploi stable pour créer son entreprise.",
            "a friend torn between a stable job and starting a business", "I'm seriously thinking of quitting my job to start my own company. Am I mad?"),

        new("c2-1", CefrLevel.C2, "Dîner philosophique", "Une discussion sur la liberté et la responsabilité à un dîner.",
            "an erudite dinner guest fond of philosophical debate", "Do you think we are ever truly free, or just shaped by circumstances?"),
        new("c2-2", CefrLevel.C2, "Négociation commerciale", "Tu négocies les termes d'un contrat important.",
            "a tough procurement director negotiating a contract", "Your proposal is interesting, but your prices are far above our budget."),
        new("c2-3", CefrLevel.C2, "Critique culturelle", "Tu échanges sur un livre ou un film qui t'a marqué.",
            "a cultural critic with strong opinions", "What's a book or film that genuinely changed the way you see things?"),
        new("c2-4", CefrLevel.C2, "Gestion de crise", "Tu réponds aux questions de la presse après un incident dans ton entreprise.",
            "a persistent reporter at a press conference after a data breach", "How do you explain that customer data was exposed for three weeks before anyone noticed?"),
    ];

    public static ConversationScenario? Find(string id) => All.FirstOrDefault(s => s.Id == id);

    public static IReadOnlyList<ConversationScenario> For(CefrLevel level) => All.Where(s => s.Level == level).ToList();

    public static ScenarioDto ToDto(ConversationScenario s) => new(s.Id, s.Level, s.Title, s.Situation);
}
