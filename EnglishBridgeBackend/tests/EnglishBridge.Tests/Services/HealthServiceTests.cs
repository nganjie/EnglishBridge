using EnglishBridge.Api.Services;
using EnglishBridge.Entities;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class HealthServiceTests(TestDatabaseFixture database)
{
    [Fact]
    public async Task Check_WithReachableDatabase_ReturnsHealthy()
    {
        await using var context = database.CreateContext();
        var service = new HealthService(context);

        var result = await service.CheckAsync(TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.ShouldNotBeNull();
        result.Data.Status.ShouldBe("healthy");
        result.Data.Database.ShouldBeTrue();
    }

    [Fact]
    public async Task Check_WithUnreachableDatabase_ReturnsUnhealthy()
    {
        var options = new DbContextOptionsBuilder<EnglishBridgeDataContext>()
            .UseNpgsql("Host=localhost;Port=1;Database=none;Username=none;Password=none;Timeout=2")
            .Options;
        await using var context = new EnglishBridgeDataContext(options);
        var service = new HealthService(context);

        var result = await service.CheckAsync(TestContext.Current.CancellationToken);

        result.Success.ShouldBeFalse();
        result.ErrorCode.ShouldBe("health.database_unreachable");
        result.Data.ShouldNotBeNull();
        result.Data.Database.ShouldBeFalse();
    }
}
