using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class AdminDomainsControllerTests(TestDatabaseFixture database) : IDisposable
{
    private readonly ApiFactory factory = new(database);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_Returns201_ThenDuplicateReturns409()
    {
        using var client = await factory.CreateAdminClientAsync();
        var name = ContentSamples.UniqueName("Http");

        using var created = await client.PostAsJsonAsync("/api/admin/domains", new { name }, ct);
        using var duplicate = await client.PostAsJsonAsync("/api/admin/domains", new { name }, ct);

        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        using var json = JsonDocument.Parse(await created.Content.ReadAsStringAsync(ct));
        json.RootElement.GetProperty("data").GetProperty("is_active").GetBoolean().ShouldBeTrue();
        duplicate.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        using var error = JsonDocument.Parse(await duplicate.Content.ReadAsStringAsync(ct));
        error.RootElement.GetProperty("error_code").GetString().ShouldBe("content.name_taken");
    }

    [Fact]
    public async Task Create_MalformedBody_Returns400WithValidationCode()
    {
        using var client = await factory.CreateAdminClientAsync();
        using var content = new StringContent("{ \"name\": 12", System.Text.Encoding.UTF8, "application/json");

        using var response = await client.PostAsync(new Uri("/api/admin/domains", UriKind.Relative), content, ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        json.RootElement.GetProperty("error_code").GetString().ShouldBe("validation.invalid");
    }

    [Fact]
    public async Task DeleteNonEmpty_Returns422_AndUnknownReturns404()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        using var client = await factory.CreateAdminClientAsync();

        using var nonEmpty = await client.DeleteAsync(new Uri($"/api/admin/domains/{theme.DomainId}", UriKind.Relative), ct);
        using var unknown = await client.DeleteAsync(new Uri($"/api/admin/domains/{Guid.NewGuid()}", UriKind.Relative), ct);

        nonEmpty.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        unknown.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Catalog_Returns200()
    {
        using var client = await factory.CreateAdminClientAsync();

        using var response = await client.GetAsync(new Uri("/api/domains", UriKind.Relative), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    public void Dispose() => factory.Dispose();
}
