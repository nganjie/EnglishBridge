using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class AdminImportControllerTests(TestDatabaseFixture database) : IDisposable
{
    private readonly ApiFactory factory = new(database);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task DryRun_Returns200WithReport_InvalidReturns400WithErrors()
    {
        using var client = await factory.CreateAdminClientAsync();
        var valid = new
        {
            domains = new[]
            {
                new
                {
                    name = ContentSamples.UniqueName("Http import"),
                    themes = new[]
                    {
                        new { name = "Maison", items = new[] { new { level = "a1", type = "word", english = "house", french = "maison", examples = new[] { new { english = "A house.", french = "Une maison." } } } } },
                    },
                },
            },
        };

        using var dryRun = await client.PostAsJsonAsync("/api/admin/import?dry_run=true", valid, ct);
        using var invalid = await client.PostAsJsonAsync("/api/admin/import", new { domains = Array.Empty<object>() }, ct);

        dryRun.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var report = JsonDocument.Parse(await dryRun.Content.ReadAsStringAsync(ct));
        report.RootElement.GetProperty("data").GetProperty("dry_run").GetBoolean().ShouldBeTrue();
        report.RootElement.GetProperty("data").GetProperty("created").GetProperty("items").GetInt32().ShouldBe(1);
        invalid.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var errors = JsonDocument.Parse(await invalid.Content.ReadAsStringAsync(ct));
        errors.RootElement.GetProperty("error_code").GetString().ShouldBe("import.invalid");
        errors.RootElement.GetProperty("data").GetProperty("errors")[0].GetProperty("path").GetString().ShouldBe("domains");
    }

    [Fact]
    public async Task AuditLog_Returns200()
    {
        using var client = await factory.CreateAdminClientAsync();

        using var response = await client.GetAsync(new Uri("/api/admin/audit-log?actor_type=user&limit=5", UriKind.Relative), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    public void Dispose() => factory.Dispose();
}
