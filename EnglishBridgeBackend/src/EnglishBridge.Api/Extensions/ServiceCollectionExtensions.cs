using EnglishBridge.Api.Services;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using Microsoft.EntityFrameworkCore;
using System.Text;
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

        var corsOrigins = configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
        services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));

        // Services métier : une ligne par interface.
        services.AddScoped<IHealthService, HealthService>();
        services.AddScoped<IContentSeedService, ContentSeedService>();
        services.AddScoped<IDomainService, DomainService>();
        services.AddScoped<IThemeService, ThemeService>();
        services.AddScoped<IItemService, ItemService>();
        services.AddScoped<ILessonService, LessonService>();
        services.AddScoped<IContentImportService, ContentImportService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IAiContentService, AiContentService>();
        services.AddScoped<IReviewService, ReviewService>();

        services.AddEnglishBridgeAccounts(configuration);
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
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IUserAdminService, UserAdminService>();
        return services;
    }
}
