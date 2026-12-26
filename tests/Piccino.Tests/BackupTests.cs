using System.Net;
using System.Net.Http.Json;
using System.Text;
using Piccino.Contracts;
using Piccino.Models;

namespace Piccino.Tests;

public class BackupTests : ApiTest
{
    private static async Task<HttpResponseMessage> RestoreAsync(HttpClient client, string backup) =>
        await client.PostAsync("/api/backup", new StringContent(backup, Encoding.UTF8, "application/json"));

    [Fact]
    public async Task Restores_everything_on_another_computer()
    {
        var expiresAt = DateTime.UtcNow.AddDays(10);
        var work = await CreateTagAsync("work", TagColor.Pink);
        var a = await CreateAsync(Request("a", "https://example.com/a", "First", work, expiresAt, 5));
        var b = await CreateAsync(Request("b"));
        await CreateGroupAsync("morning", a.Id, b.Id);
        await Client.GetAsync("/a");
        var backup = await Client.GetStringAsync("/api/backup");

        using var factory = new PiccinoFactory();
        using var other = factory.CreateApiClient();
        var response = await RestoreAsync(other, backup);

        Assert.Equal(new ImportResult(2, 0), await response.Content.ReadFromJsonAsync<ImportResult>());
        Assert.Equal(backup, await other.GetStringAsync("/api/backup"));
    }

    [Fact]
    public async Task Keeps_what_is_already_there()
    {
        await CreateAsync(Request("a", "https://example.com/old", "Old"));
        var backup = await Client.GetStringAsync("/api/backup");
        var link = (await Client.GetFromJsonAsync<LinkResponse[]>("/api/links", Json))![0];
        await Client.PutAsJsonAsync($"/api/links/{link.Id}", Request("a", "https://example.com/new", "New"), Json);
        await CreateAsync(Request("c"));

        var response = await RestoreAsync(Client, backup);

        Assert.Equal(new ImportResult(0, 1), await response.Content.ReadFromJsonAsync<ImportResult>());
        Assert.Equal("https://example.com/new", (await GetAsync(link.Id)).TargetUrl);
        Assert.Equal(["c", "a"], await GetCodesAsync());
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"tags":[],"links":[{"code":"x","targetUrl":"javascript:alert(1)","title":"x","createdAt":"2026-12-26T00:00:00Z","clickCount":0,"dailyClicks":[]}],"groups":[]}""")]
    [InlineData("""{"tags":[],"links":[{"code":"api","targetUrl":"https://example.com","title":"x","createdAt":"2026-12-26T00:00:00Z","clickCount":0,"dailyClicks":[]}],"groups":[]}""")]
    [InlineData("""{"tags":[],"links":[],"groups":[{"name":"a b","links":[]}]}""")]
    [InlineData("""{"tags":[{"name":" ","color":"blue"}],"links":[],"groups":[]}""")]
    public async Task Rejects_invalid_files(string backup)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await RestoreAsync(Client, backup)).StatusCode);
        Assert.Empty(await GetCodesAsync());
    }

    [Fact]
    public async Task Ignores_repeated_names_and_unknown_references()
    {
        const string link = """{"code":"CODE","targetUrl":"https://example.com","title":"x","createdAt":"2026-12-26T00:00:00Z","clickCount":0,"tag":"missing","dailyClicks":[]}""";
        var backup = $$"""{"tags":[],"links":[{{link.Replace("CODE", "a")}},{{link.Replace("CODE", "A")}}],"groups":[{"name":"morning","links":["a","none"]},{"name":"a","links":[]}]}""";

        var response = await RestoreAsync(Client, backup);

        Assert.Equal(new ImportResult(1, 1), await response.Content.ReadFromJsonAsync<ImportResult>());
        var group = Assert.Single((await Client.GetFromJsonAsync<GroupResponse[]>("/api/groups"))!);
        Assert.Equal("morning", group.Name);
        Assert.Single(group.LinkIds);
    }
}
