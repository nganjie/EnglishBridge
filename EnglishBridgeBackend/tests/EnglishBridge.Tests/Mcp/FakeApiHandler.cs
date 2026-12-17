using System.Net;
using System.Text;

namespace EnglishBridge.Tests.Mcp;

/// <summary>Simule l'API : enregistre la dernière requête et renvoie une réponse préparée.</summary>
public sealed class FakeApiHandler : HttpMessageHandler
{
    public HttpRequestMessage? LastRequest { get; private set; }

    public string? LastBody { get; private set; }

    public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

    public string ResponseJson { get; set; } = """{"success":true,"data":null}""";

    public Exception? Throw { get; set; }

    public HttpClient CreateClient(string token = "secret")
    {
        var client = new HttpClient(this) { BaseAddress = new Uri("http://api.test/api/") };
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = request;
        LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        if (Throw is not null)
        {
            throw Throw;
        }

        return new HttpResponseMessage(Status) { Content = new StringContent(ResponseJson, Encoding.UTF8, "application/json") };
    }
}
