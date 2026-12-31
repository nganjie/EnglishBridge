using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class MediaControllerTests(TestDatabaseFixture database) : IDisposable
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52];

    private readonly ApiFactory factory = new(database);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    public void Dispose()
    {
        factory.Dispose();
        if (Directory.Exists(factory.MediaPath))
        {
            Directory.Delete(factory.MediaPath, recursive: true);
        }
    }

    private static MultipartFormDataContent Form(byte[] bytes, string fileName, string contentType)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return new MultipartFormDataContent { { file, "file", fileName } };
    }

    private static async Task<JsonElement> BodyAsync(HttpResponseMessage response, CancellationToken ct)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return json.RootElement.Clone();
    }

    [Fact]
    public async Task Admin_UploadsAnImage_ThatAnyoneCanRead()
    {
        using var admin = await factory.CreateAdminClientAsync();
        using var form = Form(Png, "photo.bin", "application/octet-stream");

        using var uploaded = await admin.PostAsync("/api/admin/media", form, ct);
        var url = (await BodyAsync(uploaded, ct)).GetProperty("data").GetProperty("url").GetString()!;
        using var anonymous = factory.CreateClient();
        using var read = await anonymous.GetAsync(url, ct);

        uploaded.StatusCode.ShouldBe(HttpStatusCode.OK);
        url.ShouldMatch("^/api/media/[0-9a-f]{32}\\.png$");
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        read.Content.Headers.ContentType!.MediaType.ShouldBe("image/png");
        read.Headers.CacheControl!.MaxAge.ShouldBe(TimeSpan.FromDays(365));
        (await read.Content.ReadAsByteArrayAsync(ct)).ShouldBe(Png);
    }

    [Fact]
    public async Task Upload_RefusesWhatIsNotAnImage_TooLargeFiles_AndNonAdmins()
    {
        using var admin = await factory.CreateAdminClientAsync();
        using var learner = await factory.CreateLearnerClientAsync();
        using var text = Form("<svg onload=alert(1)>"u8.ToArray(), "image.png", "image/png");
        using var large = Form([.. Png, .. new byte[5 * 1024 * 1024]], "big.png", "image/png");
        using var forLearner = Form(Png, "photo.png", "image/png");

        using var notImage = await admin.PostAsync("/api/admin/media", text, ct);
        using var tooLarge = await admin.PostAsync("/api/admin/media", large, ct);
        using var forbidden = await learner.PostAsync("/api/admin/media", forLearner, ct);

        notImage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await BodyAsync(notImage, ct)).GetProperty("error_code").GetString().ShouldBe("media.invalid_file");
        (await BodyAsync(tooLarge, ct)).GetProperty("error_code").GetString().ShouldBe("media.too_large");
        forbidden.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("/api/media/0123456789abcdef0123456789abcdef.png")]
    [InlineData("/api/media/..%2Fappsettings.json")]
    public async Task Read_Answers404_ForUnknownOrInvalidNames(string url)
    {
        using var anonymous = factory.CreateClient();

        (await anonymous.GetAsync(url, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
