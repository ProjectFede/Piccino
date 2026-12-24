using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Piccino.Contracts;

namespace Piccino.Tests;

public class PiccinoFactory : WebApplicationFactory<Program>
{
    private readonly string _folder = Directory.CreateTempSubdirectory("piccino-tests-").FullName;

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("DatabasePath", Path.Combine(_folder, "test.db"));

    public HttpClient CreateApiClient() => CreateClient(new() { AllowAutoRedirect = false });

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }
}

public abstract class ApiTest : IDisposable
{
    private readonly PiccinoFactory _factory = new();

    protected ApiTest() => Client = _factory.CreateApiClient();

    protected HttpClient Client { get; }

    protected static LinkRequest Request(
        string? code = null,
        string? url = "https://example.com",
        string? title = null,
        string? tag = null,
        DateTime? expiresAt = null,
        int? clickLimit = null) => new(url, code, title, tag, expiresAt, clickLimit);

    protected Task<HttpResponseMessage> PostAsync(LinkRequest request) =>
        Client.PostAsJsonAsync("/api/links", request);

    protected async Task<LinkResponse> CreateAsync(LinkRequest request)
    {
        var response = await PostAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<LinkResponse>())!;
    }

    protected async Task<LinkResponse> GetAsync(int id) =>
        (await Client.GetFromJsonAsync<LinkResponse>($"/api/links/{id}"))!;

    protected async Task<string[]> GetCodesAsync(string query = "") =>
        [.. (await Client.GetFromJsonAsync<LinkResponse[]>($"/api/links{query}"))!.Select(l => l.Code)];

    public void Dispose()
    {
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
