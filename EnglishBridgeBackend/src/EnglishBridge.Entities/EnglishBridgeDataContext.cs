using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Entities;

public sealed class EnglishBridgeDataContext(DbContextOptions<EnglishBridgeDataContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(EnglishBridgeDataContext).Assembly);
}
