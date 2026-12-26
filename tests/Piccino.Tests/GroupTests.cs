using System.Net;
using System.Net.Http.Json;
using Piccino.Contracts;

namespace Piccino.Tests;

public class GroupTests : ApiTest
{
    private async Task<GroupResponse[]> GetGroupsAsync() =>
        (await Client.GetFromJsonAsync<GroupResponse[]>("/api/groups"))!;

    private Task<HttpResponseMessage> PostGroupAsync(string? name, params int[] linkIds) =>
        Client.PostAsJsonAsync("/api/groups", new GroupRequest(name, linkIds));

    [Fact]
    public async Task Creates_updates_and_deletes_groups()
    {
        var a = await CreateAsync(Request("a"));
        var b = await CreateAsync(Request("b"));
        var group = await CreateGroupAsync("morning", a.Id, b.Id, a.Id);
        Assert.Equal([a.Id, b.Id], group.LinkIds);

        var response = await Client.PutAsJsonAsync($"/api/groups/{group.Id}", new GroupRequest("Start", [b.Id]));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = Assert.Single(await GetGroupsAsync());
        Assert.Equal("Start", updated.Name);
        Assert.Equal([b.Id], updated.LinkIds);

        Assert.Equal(HttpStatusCode.NoContent, (await Client.DeleteAsync($"/api/groups/{group.Id}")).StatusCode);
        Assert.Empty(await GetGroupsAsync());
        Assert.Equal(["b", "a"], await GetCodesAsync());
    }

    [Fact]
    public async Task Opens_only_active_links_and_counts_clicks()
    {
        var a = await CreateAsync(Request("a", "https://example.com/a"));
        var old = await CreateAsync(Request("old", expiresAt: DateTime.UtcNow.AddDays(-1)));
        var b = await CreateAsync(Request("b", "https://example.com/b"));
        var group = await CreateGroupAsync("morning", a.Id, old.Id, b.Id);

        var response = await Client.PutAsync($"/api/groups/{group.Id}/open", null);

        Assert.Equal(new GroupOpened(2, 1), await response.Content.ReadFromJsonAsync<GroupOpened>());
        Assert.Equal(["https://example.com/a", "https://example.com/b"], OpenedPages);
        Assert.Equal(1, (await GetAsync(a.Id)).ClickCount);
        Assert.Equal(0, (await GetAsync(old.Id)).ClickCount);
    }

    [Fact]
    public async Task Does_not_open_piccino_itself()
    {
        var loop = await CreateAsync(Request("loop", "http://localhost/morning"));
        var group = await CreateGroupAsync("morning", loop.Id);
        using var request = new HttpRequestMessage(HttpMethod.Put, $"http://localhost:80/api/groups/{group.Id}/open");
        request.Headers.Host = "localhost:80";

        var response = await Client.SendAsync(request);

        Assert.Equal(new GroupOpened(0, 1), await response.Content.ReadFromJsonAsync<GroupOpened>());
        Assert.Empty(OpenedPages);
    }

    [Fact]
    public async Task Short_name_opens_the_page_for_the_group()
    {
        var group = await CreateGroupAsync("morning");

        var response = await Client.GetAsync("/MORNING");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"/#group={group.Id}", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Links_and_groups_cannot_share_a_name()
    {
        await CreateAsync(Request("docs"));
        await CreateGroupAsync("github");

        Assert.Equal(HttpStatusCode.Conflict, (await PostGroupAsync("Docs")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await PostGroupAsync("GitHub")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await PostAsync(Request("GITHUB"))).StatusCode);
        Assert.Equal("github-2", (await CreateAsync(Request(null, "https://github.com"))).Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("a b")]
    [InlineData("api")]
    [InlineData("1234567890123456789012345678901")]
    public async Task Rejects_invalid_names(string? name)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await PostGroupAsync(name)).StatusCode);
    }

    [Fact]
    public async Task Rejects_unknown_links_and_groups()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await PostGroupAsync("morning", 99)).StatusCode);
        Assert.Empty(await GetGroupsAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await Client.PutAsJsonAsync("/api/groups/99", new GroupRequest("a"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.PutAsync("/api/groups/99/open", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.DeleteAsync("/api/groups/99")).StatusCode);
    }

    [Fact]
    public async Task Deleting_a_link_removes_it_from_groups()
    {
        var a = await CreateAsync(Request("a"));
        await CreateGroupAsync("morning", a.Id);

        await Client.DeleteAsync($"/api/links/{a.Id}");

        Assert.Empty(Assert.Single(await GetGroupsAsync()).LinkIds);
    }
}
