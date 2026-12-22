using System.Net;
using System.Net.Http.Json;

namespace InvestAdvisor.Server.Tests;

public sealed class OwnerAuthenticationEndpointTests : IClassFixture<ServerTestFactory>
{
    private readonly HttpClient _client;

    public OwnerAuthenticationEndpointTests(ServerTestFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Owner_status_reports_unconfigured_instance()
    {
        using var response = await _client.GetAsync("/auth/owner");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<OwnerStatusPayload>();
        Assert.NotNull(payload);
        Assert.False(payload.Configured);
    }

    [Fact]
    public async Task Bootstrap_rejects_wrong_code()
    {
        var csrf = await GetCsrfAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/auth/bootstrap/options");
        request.Headers.Add(csrf.HeaderName, csrf.Token);
        request.Content = JsonContent.Create(new { code = "wrong-code" });

        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Mutating_request_rejects_untrusted_origin()
    {
        var csrf = await GetCsrfAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/auth/passkey/options");
        request.Headers.Add(csrf.HeaderName, csrf.Token);
        request.Headers.Add("Origin", "https://attacker.example");

        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Mutating_request_rejects_missing_anti_forgery_token()
    {
        using var response = await _client.PostAsync(
            "/auth/passkey/options",
            JsonContent.Create(new { }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Import_status_requires_owner_authentication()
    {
        using var response = await _client.GetAsync($"/api/imports/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<(string HeaderName, string? Token)> GetCsrfAsync()
    {
        using var response = await _client.GetAsync("/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<CsrfPayload>();
        Assert.NotNull(payload);
        Assert.False(string.IsNullOrWhiteSpace(payload.Token));
        return (payload.HeaderName ?? "RequestVerificationToken", payload.Token);
    }

    private sealed class CsrfPayload
    {
        public string? HeaderName { get; set; }

        public string? Token { get; set; }
    }

    private sealed class OwnerStatusPayload
    {
        public bool Configured { get; set; }
    }
}
