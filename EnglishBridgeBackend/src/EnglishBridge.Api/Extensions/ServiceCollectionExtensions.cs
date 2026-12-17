using EnglishBridge.Api.Services;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using Microsoft.EntityFrameworkCore;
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

        return services;
    }
}
