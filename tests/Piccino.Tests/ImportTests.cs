using System.Net;
using System.Net.Http.Json;
using Piccino.Contracts;

namespace Piccino.Tests;

public class ImportTests : ApiTest
{
    private Task<HttpResponseMessage> ImportAsync(params LinkRequest[] links) =>
        Client.PostAsJsonAsync("/api/links/import", new ImportRequest(links), Json);

    [Fact]
    public async Task Creates_names_and_skips_saved_addresses()
    {
        await CreateAsync(Request("saved", "https://example.com/saved"));

        var response = await ImportAsync(
            Request(url: "https://github.com/a", title: "A"),
            Request(url: "https://github.com/b"),
            Request(url: "https://github.com/a"),
            Request(url: "https://example.com/saved"));

        Assert.Equal(new ImportResult(2, 2), await response.Content.ReadFromJsonAsync<ImportResult>());
        Assert.Equal(["github-2", "github", "saved"], await GetCodesAsync());
    }

    [Fact]
    public async Task Imports_nothing_when_an_address_is_invalid()
    {
        var response = await ImportAsync(Request(url: "https://example.com"), Request(url: "javascript:alert(1)"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await ImportAsync()).StatusCode);
        Assert.Empty(await GetCodesAsync());
    }
}
