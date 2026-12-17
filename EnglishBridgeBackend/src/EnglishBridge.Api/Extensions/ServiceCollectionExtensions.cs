using EnglishBridge.Api.Services;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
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

        services.AddDbContext<EnglishBridgeDataContext>((sp, options) => options
            .UseNpgsql(sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.Default)
            .UseSnakeCaseNamingConvention());

        services.AddSingleton(TimeProvider.System);

        services.AddControllers().AddJsonOptions(o => JsonDefaults.Apply(o.JsonSerializerOptions));
        services.ConfigureHttpJsonOptions(o => JsonDefaults.Apply(o.SerializerOptions));

        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();
        services.AddOpenApi();

        var corsOrigins = configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
        services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));

        // Services métier : une ligne par interface.
        services.AddScoped<IHealthService, HealthService>();

        return services;
    }
}
