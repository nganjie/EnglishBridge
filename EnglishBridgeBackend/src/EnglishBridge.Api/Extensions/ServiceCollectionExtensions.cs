using EnglishBridge.Api.Services;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>Enregistre tout ce dont l'API a besoin : base de données, JSON, erreurs, CORS et services métier.</summary>
    public static IServiceCollection AddEnglishBridge(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Default), "ConnectionStrings:Default est obligatoire.")
            .ValidateOnStart();

        services.AddOptions<AiOptions>().Bind(configuration.GetSection(AiOptions.SectionName));
        services.AddOptions<LearningOptions>()
            .Bind(configuration.GetSection(LearningOptions.SectionName))
            .Validate(o => o.NewItemsPerDay > 0 && o.MaxReviewsPerDay > 0, "Learning : les quotas doivent être positifs.")
            .Validate(o => o.AcquiredDays > 0 && o.MasteredDays > o.AcquiredDays, "Learning : MasteredDays doit dépasser AcquiredDays.")
            .ValidateOnStart();

        services.AddOptions<TestsOptions>()
            .Bind(configuration.GetSection(TestsOptions.SectionName))
            .Validate(o => o.PassScore is > 0 and <= 100 && o.AcquiredShare is >= 0 and <= 100, "Tests : les pourcentages vont de 0 à 100.")
            .Validate(o => o.MaxQuestions > 0 && o.MaxFreeExercises >= 0 && o.QuizMinItems > 0, "Tests : les nombres de questions doivent être positifs.")
            .Validate(o => o.QuizMinQuestions > 0 && o.QuizMaxQuestions >= o.QuizMinQuestions, "Tests : QuizMaxQuestions doit atteindre QuizMinQuestions.")
            .ValidateOnStart();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IAuditActorAccessor>(sp => sp.GetRequiredService<ICurrentUserService>());

        services.AddDbContext<EnglishBridgeDataContext>((sp, options) => options
            .UseNpgsql(sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.Default)
            .UseSnakeCaseNamingConvention());

        services.AddSingleton(TimeProvider.System);

        services.AddControllers(o => o.ModelBinderProviders.Insert(0, new SnakeCaseEnumModelBinderProvider()))
            .AddJsonOptions(o => JsonDefaults.Apply(o.JsonSerializerOptions))
            .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = InvalidRequest.CreateResponse);
        services.ConfigureHttpJsonOptions(o => JsonDefaults.Apply(o.SerializerOptions));

        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();
        services.AddOpenApi();

        var corsOrigins = CorsOrigins.Read(configuration);
        // Origine du site (sous-domaine distinct en production). Aucun cookie : la session est le jeton JWT.
        services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));

        // Services métier : une ligne par interface.
        services.AddScoped<IHealthService, HealthService>();
        services.AddScoped<IContentSeedService, ContentSeedService>();
        services.AddScoped<IDomainService, DomainService>();
        services.AddScoped<IThemeService, ThemeService>();
        services.AddScoped<IItemService, ItemService>();
        services.AddScoped<ILessonService, LessonService>();
        services.AddScoped<IExerciseService, ExerciseService>();
        services.AddScoped<ITestService, TestService>();
        services.AddScoped<IPlacementService, PlacementService>();
        services.AddScoped<ILevelService, LevelService>();
        services.AddScoped<IContentImportService, ContentImportService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IAiContentService, AiContentService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddSingleton<IFsrsScheduler, FsrsScheduler>();
        services.AddSingleton<IAnswerChecker, AnswerChecker>();
        services.AddSingleton<IQuestionBuilder, QuestionBuilder>();
        services.AddSingleton<IQuestionGrader, QuestionGrader>();
        services.AddScoped<IStudySessionService, StudySessionService>();
        services.AddScoped<IPracticeService, PracticeService>();
        services.AddScoped<IProgressService, ProgressService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddOptions<PushOptions>().Bind(configuration.GetSection(PushOptions.SectionName));
        services.AddSingleton<IPushSender, PushSender>();
        services.AddScoped<IReminderService, ReminderService>();
        services.AddHostedService<ReminderWorker>();
        services.AddOptions<ClaudeOptions>().Bind(configuration.GetSection(ClaudeOptions.SectionName));
        services.AddSingleton<IWritingCorrector, ClaudeWritingCorrector>();
        services.AddScoped<IWritingService, WritingService>();
        services.AddSingleton<IConversationPartner, ClaudeConversationPartner>();
        services.AddScoped<IConversationService, ConversationService>();
        services.AddScoped<IChallengeService, ChallengeService>();
        services.AddScoped<IMistakeService, MistakeService>();
        services.AddScoped<IImmersionService, ImmersionService>();
        services.AddScoped<IExportService, ExportService>();
        services.AddScoped<IPlatformSettingsService, PlatformSettingsService>();

        services.AddEnglishBridgeAccounts(configuration);
        services.AddEnglishBridgeAuthentication(configuration);
        return services;
    }

    /// <summary>
    /// Authentification : jeton d'accès JWT (signature, durée, tampon de sécurité du compte) et jeton de l'IA ;
    /// politiques Learner, Admin et Ai ; limitation des tentatives de connexion et d'inscription.
    /// </summary>
    private static IServiceCollection AddEnglishBridgeAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        var aiToken = configuration.GetSection(AiOptions.SectionName).Get<AiOptions>()?.Token;

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.MapInboundClaims = false;
                o.ForwardDefaultSelector = context => AiAuthenticationHandler.IsAiRequest(context, aiToken) ? AiAuthenticationHandler.SchemeName : null;
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = Encoding.UTF8.GetByteCount(jwt.SigningKey) >= 32 ? TokenService.SigningKey(jwt) : null,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    NameClaimType = AuthClaims.Name,
                    RoleClaimType = AuthClaims.Role,
                    ClockSkew = TimeSpan.FromSeconds(30),
                };
                o.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var principal = context.Principal!;
                        var sessions = context.HttpContext.RequestServices.GetRequiredService<ISessionValidationService>();
                        if (!Guid.TryParse(principal.FindFirst(AuthClaims.Subject)?.Value, out var userId)
                            || !await sessions.IsCurrentAsync(userId, principal.FindFirst(AuthClaims.Stamp)?.Value, context.HttpContext.RequestAborted))
                        {
                            context.Fail("Session révoquée.");
                        }
                    },
                    OnChallenge = context =>
                    {
                        context.HandleResponse();
                        var code = context.AuthenticateFailure is null ? AuthErrorCodes.Unauthenticated : AuthErrorCodes.InvalidToken;
                        return AuthResponses.WriteAsync(context.Response, StatusCodes.Status401Unauthorized, code);
                    },
                    OnForbidden = context => AuthResponses.WriteAsync(context.Response, StatusCodes.Status403Forbidden, AuthErrorCodes.Forbidden),
                };
            })
            .AddScheme<AuthenticationSchemeOptions, AiAuthenticationHandler>(AiAuthenticationHandler.SchemeName, null);

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthPolicies.Learner, p => p.RequireRole(Role.Learner))
            .AddPolicy(AuthPolicies.Admin, p => p.RequireRole(Role.Admin))
            .AddPolicy(AuthPolicies.Ai, p => p.RequireRole(AuthPolicies.Ai));

        services.AddEnglishBridgeReverseProxy(configuration);

        var attemptsPerMinute = configuration.GetSection(AccountOptions.SectionName).Get<AccountOptions>()?.AuthAttemptsPerMinute ?? 10;
        services.AddRateLimiter(o =>
        {
            o.AddPolicy(RateLimitPolicies.Authentication, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = attemptsPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
            o.OnRejected = (context, ct) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                return new ValueTask(context.HttpContext.Response.WriteAsJsonAsync(ApiResponse.Fail(AuthErrorCodes.TooManyRequests), ct));
            };
        });

        return services;
    }

    /// <summary>
    /// Proxy frontal : l'adresse du visiteur et le schéma sont lus dans <c>X-Forwarded-For</c> et
    /// <c>X-Forwarded-Proto</c>, seulement si l'appel vient d'un réseau de confiance (<see cref="ReverseProxyOptions"/>).
    /// </summary>
    public static IServiceCollection AddEnglishBridgeReverseProxy(this IServiceCollection services, IConfiguration configuration)
    {
        var configured = configuration.GetSection(ReverseProxyOptions.SectionName).Get<ReverseProxyOptions>()?.KnownNetworks;
        IEnumerable<string> networks = configured is { Count: > 0 } ? configured : ReverseProxyOptions.DefaultKnownNetworks;

        services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            o.KnownProxies.Clear();
            o.KnownIPNetworks.Clear();
            foreach (var network in networks)
            {
                o.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
            }
        });

        return services;
    }

    /// <summary>
    /// Comptes : Identity (sans ses cookies), règles de mot de passe et de verrouillage, jetons et services de comptes.
    /// Séparé pour être réutilisé tel quel par les tests de services.
    /// </summary>
    public static IServiceCollection AddEnglishBridgeAccounts(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(o => Encoding.UTF8.GetByteCount(o.SigningKey) >= 32, "Jwt:SigningKey est obligatoire (32 octets au moins).")
            .ValidateOnStart();
        services.AddOptions<AccountOptions>().Bind(configuration.GetSection(AccountOptions.SectionName));

        services.AddIdentityCore<User>(o =>
            {
                // Spec comptes, C6 : 8 caractères, sans règle de composition ; verrouillage de 15 minutes après 5 échecs.
                o.Password.RequiredLength = 8;
                o.Password.RequireDigit = false;
                o.Password.RequireLowercase = false;
                o.Password.RequireUppercase = false;
                o.Password.RequireNonAlphanumeric = false;
                o.Password.RequiredUniqueChars = 1;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                o.Lockout.AllowedForNewUsers = true;
                o.User.RequireUniqueEmail = true;
                o.User.AllowedUserNameCharacters = string.Empty; // le nom d'utilisateur est l'e-mail
            })
            .AddRoles<Role>()
            .AddEntityFrameworkStores<EnglishBridgeDataContext>()
            .AddPasswordValidator<CommonPasswordValidator>();

        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAdminBootstrapService, AdminBootstrapService>();
        services.AddMemoryCache();
        services.AddScoped<ISessionValidationService, SessionValidationService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IUserAdminService, UserAdminService>();
        services.AddOptions<EmailOptions>().Bind(configuration.GetSection(EmailOptions.SectionName));
        services.AddSingleton<IEmailService, SmtpEmailService>();
        services.AddScoped<IPasswordResetService, PasswordResetService>();
        services.AddOptions<MediaOptions>().Bind(configuration.GetSection(MediaOptions.SectionName));
        services.AddSingleton<IMediaService, MediaService>();
        return services;
    }
}
