using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
namespace EnglishBridgeBackend.Entities;

public class EnglishBridgeDataContext
{
    private string? _connectionString = null;//"Host=localhost;Database=ssmp_db_local;Username=postgres;Password=A$techqaz321;Include Error Detail=True";

    //public SmartSchoolDataContext(string connectionString = "")
    //{
    //    if (connectionString != "")
    //    {
    //        _connectionString = connectionString;
    //    }
    //    //AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

    //}

    /// <summary>
    /// for testing purpose only In-Memory DB
    /// </summary>
    /// <param name="options"></param>
    public EnglishBridgeDataContext(DbContextOptions options) : base(options)
    {
    }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        // Fallback for EF CLI tools (migrations) when DI is not available
        if (!options.IsConfigured)
        {
            _connectionString ??= ConnectionStringProvider.ConnectionString;
            options.UseNpgsql(_connectionString);
            options.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
        }
        base.OnConfiguring(options);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        if (Database.IsNpgsql())
        {
            modelBuilder.HasPostgresExtension("uuid-ossp");
            // Sprint 37 F7 — trigram search on chat messages
            modelBuilder.HasPostgresExtension("pg_trgm");
            // Recherche de matieres insensible aux accents (SubjectExtension.Search).
            modelBuilder.HasPostgresExtension("unaccent");
        }

    }
}

