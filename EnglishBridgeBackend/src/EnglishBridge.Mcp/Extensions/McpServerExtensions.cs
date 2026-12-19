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
        EnglishBridge is a platform to learn English (CEFR A1 to C2) for French-speaking learners.
        Content is organised in domains → themes; each theme holds items (words, expressions, chunks, grammar rules),
        short bilingual lessons, exercises and immersion resources, per CEFR level.
        Before adding anything, read the editorial guide with get_editorial_guide (also the resource
        englishbridge://guides/charte-editoriale): it gives the programme, the method, the quality checklist and
        reference examples. Then call get_coverage to choose an incomplete theme, list_rejections to avoid past
        mistakes, and get_theme_content to avoid duplicates. Never copy copyrighted text: write original content.
        Everything you add or modify waits for the owner's review and becomes visible to learners once validated.
        Ready-made prompts: fill_level, fill_theme, cover_mistakes, add_saved_words.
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
            .WithTools<ImmersionTools>(JsonDefaults.Options)
            .WithTools<GuideTools>(JsonDefaults.Options)
            .WithResources<GuideResources>()
            .WithPrompts<WorkPrompts>(JsonDefaults.Options);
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
