using EnglishBridge.Entities.Data;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class AccountSchemaTests(TestDatabaseFixture database)
{
    [Fact]
    public async Task Migration_CreatesLearnerAndAdminRoles()
    {
        await using var context = database.CreateContext();

        var roles = await context.Roles.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken);

        roles.Select(r => (r.Id, r.Name)).ShouldBe([(Role.LearnerId, Role.Learner), (Role.AdminId, Role.Admin)], ignoreOrder: true);
    }
}
