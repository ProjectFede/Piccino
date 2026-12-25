using System.Net;
using System.Net.Http.Json;
using Piccino.Contracts;

namespace Piccino.Tests;

public class BulkTests : ApiTest
{
    private Task<HttpResponseMessage> DeleteAsync(params int[] ids) =>
        Client.PostAsJsonAsync("/api/links/delete", new DeleteLinksRequest(ids));

    private Task<HttpResponseMessage> ChangeTagAsync(int? tagId, params int[] ids) =>
        Client.PutAsJsonAsync("/api/links/tag", new ChangeTagRequest(ids, tagId));

    [Fact]
    public async Task Deletes_only_selected_links()
    {
        var a = await CreateAsync(Request("a"));
        var b = await CreateAsync(Request("b"));
        await CreateAsync(Request("c"));
        await Client.GetAsync("/a");

        var response = await DeleteAsync(a.Id, b.Id, a.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["c"], await GetCodesAsync());
    }

    [Fact]
    public async Task Deletes_nothing_when_a_link_is_missing()
    {
        var a = await CreateAsync(Request("a"));
        var b = await CreateAsync(Request("b"));
        await Client.GetAsync("/a");

        var response = await DeleteAsync(a.Id, 99, b.Id);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(["a", "b"], await GetCodesAsync());
        Assert.Equal(1, Assert.Single((await GetAsync(a.Id)).DailyClicks).Count);
    }

    [Fact]
    public async Task Changes_and_removes_tag_of_selected_links()
    {
        var work = await CreateTagAsync("lavoro");
        var study = await CreateTagAsync("studio");
        var a = await CreateAsync(Request("a", tagId: work));
        var b = await CreateAsync(Request("b"));
        var c = await CreateAsync(Request("c", tagId: work));

        Assert.Equal(HttpStatusCode.NoContent, (await ChangeTagAsync(study, a.Id, b.Id)).StatusCode);

        Assert.Equal("studio", (await GetAsync(a.Id)).Tag?.Name);
        Assert.Equal("studio", (await GetAsync(b.Id)).Tag?.Name);
        Assert.Equal("lavoro", (await GetAsync(c.Id)).Tag?.Name);

        Assert.Equal(HttpStatusCode.NoContent, (await ChangeTagAsync(null, a.Id, c.Id)).StatusCode);

        Assert.Null((await GetAsync(a.Id)).Tag);
        Assert.Equal("studio", (await GetAsync(b.Id)).Tag?.Name);
        Assert.Null((await GetAsync(c.Id)).Tag);
    }

    [Fact]
    public async Task Changes_no_tag_when_a_link_or_the_tag_is_missing()
    {
        var work = await CreateTagAsync("lavoro");
        var study = await CreateTagAsync("studio");
        var a = await CreateAsync(Request("a", tagId: work));
        var b = await CreateAsync(Request("b", tagId: work));

        Assert.Equal(HttpStatusCode.NotFound, (await ChangeTagAsync(study, a.Id, b.Id, 99)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await ChangeTagAsync(99, a.Id, b.Id)).StatusCode);

        Assert.Equal("lavoro", (await GetAsync(a.Id)).Tag?.Name);
        Assert.Equal("lavoro", (await GetAsync(b.Id)).Tag?.Name);
    }

    [Fact]
    public async Task Handles_many_links()
    {
        var ids = new List<int>();
        for (var i = 0; i < 150; i++)
        {
            ids.Add((await CreateAsync(Request($"link-{i}"))).Id);
        }

        Assert.Equal(HttpStatusCode.NoContent, (await DeleteAsync([.. ids])).StatusCode);
        Assert.Empty(await GetCodesAsync());
    }

    [Fact]
    public async Task Rejects_empty_selection()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await DeleteAsync()).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await ChangeTagAsync(null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Client.PostAsJsonAsync("/api/links/delete", new { })).StatusCode);
    }
}
