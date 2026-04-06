using System.Net;

namespace TimeClock.Tests.TestHelpers;

/// <summary>
/// Routes HTTP requests to pre-registered responses by URL substring match.
/// Useful for mocking TimeService's dual-API calls.
/// </summary>
public class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly List<(string UrlSubstring, HttpResponseMessage Response)> _routes = new();

    public FakeHttpMessageHandler Respond(string urlSubstring, string jsonBody,
        HttpStatusCode status = HttpStatusCode.OK)
    {
        _routes.Add((urlSubstring, new HttpResponseMessage(status)
        {
            Content = new StringContent(jsonBody, System.Text.Encoding.UTF8, "application/json")
        }));
        return this;
    }

    public FakeHttpMessageHandler RespondError(string urlSubstring,
        HttpStatusCode status = HttpStatusCode.ServiceUnavailable)
    {
        _routes.Add((urlSubstring, new HttpResponseMessage(status)));
        return this;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var url = request.RequestUri?.ToString() ?? string.Empty;
        foreach (var (sub, resp) in _routes)
        {
            if (url.Contains(sub, StringComparison.OrdinalIgnoreCase))
                return Task.FromResult(resp);
        }
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
