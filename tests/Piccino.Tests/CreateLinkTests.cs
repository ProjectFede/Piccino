using System.Net;
using System.Net.Http.Json;
using Piccino.Contracts;

namespace Piccino.Tests;

public class CreateLinkTests : ApiTest
{
    [Fact]
    public async Task Creates_link_with_all_values()
    {
        var expiresAt = new DateTime(2099, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var tagId = await CreateTagAsync("lavoro");

        var response = await PostAsync(Request("gh", "https://github.com/ProjectFede", "Il mio GitHub", tagId, expiresAt, 50));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var link = await GetAsync((await response.Content.ReadFromJsonAsync<LinkResponse>(Json))!.Id);
        Assert.Equal("gh", link.Code);
        Assert.Equal("https://github.com/ProjectFede", link.TargetUrl);
        Assert.Equal("Il mio GitHub", link.Title);
        Assert.Equal("lavoro", link.Tag?.Name);
        Assert.Equal(expiresAt, link.ExpiresAt);
        Assert.Equal(DateTimeKind.Utc, link.ExpiresAt!.Value.Kind);
        Assert.Equal(DateTimeKind.Utc, link.CreatedAt.Kind);
        Assert.Equal(50, link.ClickLimit);
        Assert.Equal(0, link.ClickCount);
        Assert.True(link.IsActive);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Generates_code_and_title_when_missing(string? empty)
    {
        var link = await CreateAsync(Request(empty, "https://learn.microsoft.com/dotnet", empty));

        Assert.Equal("microsoft", link.Code);
        Assert.Equal("learn.microsoft.com", link.Title);
    }

    [Theory]
    [InlineData("https://www.github.com/ProjectFede/Piccino", "github")]
    [InlineData("https://it.pinterest.com", "pinterest")]
    [InlineData("https://www.bbc.co.uk/news", "bbc")]
    [InlineData("https://www.gov.uk", "gov")]
    [InlineData("http://localhost:3000", "localhost")]
    [InlineData("http://192.168.1.1/admin", "192-168-1-1")]
    [InlineData("http://[::1]:8080", "1")]
    [InlineData("https://api.com", "api-2")]
    [InlineData("https://un-nome-di-sito-davvero-lunghissimo.it", "un-nome-di-sito-davvero")]
    public async Task Takes_code_from_url(string url, string code)
    {
        var link = await CreateAsync(Request(url: url));

        Assert.Equal(code, link.Code);
    }

    [Fact]
    public async Task Gives_different_codes_to_links_of_the_same_site()
    {
        var codes = new List<string>();
        foreach (var url in new[] { "https://google.com", "https://drive.google.com", "https://drive.google.com/a", "https://google.com/b" })
        {
            codes.Add((await CreateAsync(Request(url: url))).Code);
        }

        Assert.Equal(["google", "google-drive", "google-2", "google-3"], codes);
    }

    [Fact]
    public async Task Creates_all_links_without_code_that_arrive_together()
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => PostAsync(Request())));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        Assert.Equal(10, (await GetCodesAsync()).Distinct().Count());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("github.com")]
    [InlineData("/relative")]
    [InlineData("ftp://example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("file:///C:/Windows")]
    public async Task Rejects_invalid_url(string? url)
    {
        var response = await PostAsync(Request(url: url));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("a b")]
    [InlineData("a/b")]
    [InlineData("app.js")]
    [InlineData("però")]
    [InlineData("a_b")]
    [InlineData("1234567890123456789012345678901")]
    [InlineData("api")]
    [InlineData("OpenApi")]
    [InlineData("SCALAR")]
    public async Task Rejects_invalid_or_reserved_code(string code)
    {
        var response = await PostAsync(Request(code));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Rejects_values_out_of_range()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(Request(clickLimit: 0))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(Request(title: new string('a', 201)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(Request(tagId: 99))).StatusCode);
    }

    [Fact]
    public async Task Rejects_code_in_use_ignoring_case()
    {
        await CreateAsync(Request("docs"));

        var response = await PostAsync(Request("DOCS"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("/DOCS è già in uso", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Creates_code_once_when_requests_arrive_together()
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => PostAsync(Request("same"))));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(19, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(["same"], await GetCodesAsync());
    }
}
