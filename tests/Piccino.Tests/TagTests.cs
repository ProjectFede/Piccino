using System.Net;
using System.Net.Http.Json;
using System.Text;
using Piccino.Contracts;
using Piccino.Models;

namespace Piccino.Tests;

public class TagTests : ApiTest
{
    private async Task<TagSummary[]> GetTagsAsync() =>
        (await Client.GetFromJsonAsync<TagSummary[]>("/api/tags", Json))!;

    private Task<HttpResponseMessage> PutAsync(int id, TagRequest request) =>
        Client.PutAsJsonAsync($"/api/tags/{id}", request, Json);

    [Fact]
    public async Task Lists_tags_with_link_count()
    {
        var work = await CreateTagAsync("lavoro", TagColor.Pink);
        await CreateTagAsync("casa", TagColor.Blue);
        await CreateAsync(Request("a", tagId: work));
        await CreateAsync(Request("b", tagId: work));

        var tags = await GetTagsAsync();

        Assert.Equal([("casa", TagColor.Blue, 0), ("lavoro", TagColor.Pink, 2)], tags.Select(t => (t.Name, t.Color, t.LinkCount)));
        Assert.Contains("\"color\":\"pink\"", await Client.GetStringAsync("/api/links"));
    }

    [Fact]
    public async Task Gives_different_colors_when_not_chosen()
    {
        foreach (var name in new[] { "a", "b", "c", "d", "e" })
        {
            await CreateTagAsync(name);
        }

        Assert.Equal(5, (await GetTagsAsync()).Select(t => t.Color).Distinct().Count());
    }

    [Fact]
    public async Task Renames_and_recolors_tag_in_its_links()
    {
        var id = await CreateTagAsync("lavoro", TagColor.Blue);
        var link = await CreateAsync(Request("a", tagId: id));

        var response = await PutAsync(id, new("ufficio", TagColor.Orange));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new TagResponse(id, "ufficio", TagColor.Orange), (await GetAsync(link.Id)).Tag);
    }

    [Fact]
    public async Task Deleting_tag_keeps_its_links()
    {
        var id = await CreateTagAsync("lavoro");
        var link = await CreateAsync(Request("a", tagId: id));

        var response = await Client.DeleteAsync($"/api/tags/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null((await GetAsync(link.Id)).Tag);
        Assert.Empty(await GetTagsAsync());
    }

    [Fact]
    public async Task Rejects_name_in_use_ignoring_case()
    {
        await CreateTagAsync("lavoro");
        var other = await CreateTagAsync("studio");

        Assert.Equal(HttpStatusCode.Conflict, (await Client.PostAsJsonAsync("/api/tags", new TagRequest("LAVORO"), Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await PutAsync(other, new("Lavoro"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PutAsync(other, new("Studio"))).StatusCode);
    }

    [Theory]
    [InlineData("""{"name":" "}""")]
    [InlineData("""{"name":"una descrizione troppo lunga per un tag"}""")]
    [InlineData("""{"name":"lavoro","color":"yellow"}""")]
    [InlineData("""{"name":"lavoro","color":99}""")]
    public async Task Rejects_invalid_tag(string json)
    {
        var response = await Client.PostAsync("/api/tags", new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Returns_not_found_for_unknown_id()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await PutAsync(99, new("lavoro"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.DeleteAsync("/api/tags/99")).StatusCode);
    }
}
