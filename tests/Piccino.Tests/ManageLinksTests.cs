using System.Net;
using System.Net.Http.Json;
using Piccino.Contracts;

namespace Piccino.Tests;

public class ManageLinksTests : ApiTest
{
    private Task<HttpResponseMessage> PutAsync(int id, LinkRequest request) =>
        Client.PutAsJsonAsync($"/api/links/{id}", request);

    [Fact]
    public async Task Filters_by_search_status_and_tag()
    {
        await CreateAsync(Request("gh", "https://github.com", "Il mio GitHub", "lavoro"));
        await CreateAsync(Request("docs", "https://learn.microsoft.com", "Sconto 100%", "studio"));
        await CreateAsync(Request("old", "https://store.example.com", "Offerta", "studio", DateTime.UtcNow.AddDays(-1)));

        Assert.Equal(["old", "docs", "gh"], await GetCodesAsync());
        Assert.Equal(["gh"], await GetCodesAsync("?search=github"));
        Assert.Equal(["docs"], await GetCodesAsync("?search=%25"));
        Assert.Equal(["docs", "gh"], await GetCodesAsync("?status=active"));
        Assert.Equal(["old"], await GetCodesAsync("?status=expired"));
        Assert.Equal(["old", "docs"], await GetCodesAsync("?tag=STUDIO"));
        Assert.Equal(["docs"], await GetCodesAsync("?tag=studio&status=active"));
    }

    [Fact]
    public async Task Updates_link_and_keeps_code_and_clicks()
    {
        var link = await CreateAsync(Request("gh", tag: "lavoro", clickLimit: 5));
        await Client.GetAsync("/gh");

        var response = await PutAsync(link.Id, Request(url: "https://github.com", title: "GitHub", tag: "studio"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        link = await GetAsync(link.Id);
        Assert.Equal("gh", link.Code);
        Assert.Equal("https://github.com", link.TargetUrl);
        Assert.Equal("GitHub", link.Title);
        Assert.Equal("studio", link.Tag?.Name);
        Assert.Null(link.ClickLimit);
        Assert.Equal(1, link.ClickCount);
    }

    [Fact]
    public async Task Update_removes_tag()
    {
        var link = await CreateAsync(Request("gh", tag: "lavoro"));

        await PutAsync(link.Id, Request());

        Assert.Null((await GetAsync(link.Id)).Tag);
    }

    [Fact]
    public async Task Update_rejects_code_in_use()
    {
        await CreateAsync(Request("docs"));
        var link = await CreateAsync(Request("gh"));

        var response = await PutAsync(link.Id, Request("Docs"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("gh", (await GetAsync(link.Id)).Code);
    }

    [Fact]
    public async Task Links_share_tag_ignoring_case()
    {
        var first = await CreateAsync(Request("a", tag: "lavoro"));
        var second = await CreateAsync(Request("b", tag: "LAVORO"));

        Assert.Equal(first.Tag, second.Tag);
    }

    [Fact]
    public async Task Deletes_link()
    {
        var link = await CreateAsync(Request("gh", tag: "lavoro"));
        await Client.GetAsync("/gh");

        var response = await Client.DeleteAsync($"/api/links/{link.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync("/gh")).StatusCode);
        Assert.Empty(await GetCodesAsync());
    }

    [Fact]
    public async Task Returns_not_found_for_unknown_id()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync("/api/links/99")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PutAsync(99, Request())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.DeleteAsync("/api/links/99")).StatusCode);
    }
}
