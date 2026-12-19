using System.Net.Http.Headers;
using System.Reflection;
using EnglishBridge.Mcp.Services;
using EnglishBridge.Mcp.Services.Interfaces;
using EnglishBridge.Mcp.Tools;
using EnglishBridge.Models;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;

namespace EnglishBridge.Mcp.Extensions;

public static class McpServerExtensions
{
    /// <summary>Consignes générales envoyées au client à l'initialisation, valables pour toute IA.</summary>
    public const string Instructions = """
        EnglishBridge is a personal platform to learn English (CEFR A1 to C2) for a French-speaking learner.
        Content is organised in domains → themes; each theme holds items (words, expressions, chunks, grammar rules)
        short bilingual lessons and exercises (used in quizzes and end-of-theme tests), per CEFR level.
        Workflow: call get_catalog, then get_theme_content (or search_items) before adding anything; add items in
        batches of one level; never re-add rejected content. Everything you add or modify waits for the owner's
        review and becomes visible to the learner only once validated.
        Quality: rely on recognised references (CEFR descriptors, reputable learner's dictionaries and grammars),
        use natural, current English, give IPA between slashes, write French translations and notes for a French
        speaker, and give at least one example sentence pair per item.
        Traps: the domain "Faux amis et pièges" gathers false friends and French-influenced mistakes; check
        list_frequent_mistakes regularly and cover the recurring mistakes of learners there.
        Immersion: add real videos, podcasts and articles (or short texts read in the app) per theme and level with
        add_resource; check list_saved_words regularly and add the uncovered words as items.
        """;

    /// <summary>Client de l'API, outils et consignes ; le transport (HTTP ou stdio) est ajouté par l'appelant.</summary>
    public static IMcpServerBuilder AddEnglishBridgeMcp(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ApiClientOptions>()
            .Bind(configuration.GetSection(ApiClientOptions.SectionName))
            .Validate(o => o.BaseUrl is not null, "Api:BaseUrl est obligatoire (adresse de l'API EnglishBridge).")
            .Validate(o => !string.IsNullOrWhiteSpace(o.Token), "Api:Token est obligatoire (même valeur que Ai:Token de l'API).")
            .ValidateOnStart();

        services.AddHttpClient<IEnglishBridgeApiClient, EnglishBridgeApiClient>((sp, http) =>
        {
            var options = sp.GetRequiredService<IOptions<ApiClientOptions>>().Value;
            http.BaseAddress = new Uri(options.BaseUrl!, "api/");
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.Token);
        });

        return services
            .AddMcpServer(o =>
            {
                o.ServerInfo = new Implementation
                {
                    Name = "englishbridge",
                    Title = "EnglishBridge",
                    Version = typeof(McpServerExtensions).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0",
                };
                o.ServerInstructions = Instructions;
            })
            .WithTools<CatalogTools>(JsonDefaults.Options)
            .WithTools<OrganisationTools>(JsonDefaults.Options)
            .WithTools<ItemTools>(JsonDefaults.Options)
            .WithTools<LessonTools>(JsonDefaults.Options)
            .WithTools<ExerciseTools>(JsonDefaults.Options)
            .WithTools<ImportTools>(JsonDefaults.Options)
            .WithTools<ImmersionTools>(JsonDefaults.Options);
    }

    /// <summary>Mode HTTP : jeton d'accès obligatoire (refus de démarrer sans), puis point MCP sur <c>/mcp</c>.</summary>
    public static WebApplication UseEnglishBridgeMcp(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var access = app.Services.GetRequiredService<IOptions<McpAccessOptions>>().Value;
        if (string.IsNullOrWhiteSpace(access.AccessToken))
        {
            throw new InvalidOperationException(
                "Mcp:AccessToken est obligatoire en mode HTTP : définissez-le avec dotnet user-secrets ou la variable Mcp__AccessToken.");
        }

        app.UseMiddleware<AccessTokenMiddleware>();
        app.MapMcp("/mcp");
        return app;
    }
}
