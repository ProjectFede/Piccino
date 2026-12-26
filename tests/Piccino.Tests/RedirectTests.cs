using System.Net;

namespace Piccino.Tests;

public class RedirectTests : ApiTest
{
    [Fact]
    public async Task Redirects_and_counts_click()
    {
        var link = await CreateAsync(Request("gh", "https://github.com/ProjectFede?tab=repositories"));

        var response = await Client.GetAsync("/GH");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal("https://github.com/ProjectFede?tab=repositories", response.Headers.Location?.AbsoluteUri);
        Assert.True(response.Headers.CacheControl?.NoStore);
        link = await GetAsync(link.Id);
        Assert.Equal(1, link.ClickCount);
        var day = Assert.Single(link.DailyClicks);
        Assert.Equal(DateOnly.FromDateTime(DateTime.Now), day.Date);
        Assert.Equal(1, day.Count);
    }

    [Fact]
    public async Task Redirects_to_url_with_non_ascii_characters()
    {
        await CreateAsync(Request("cafe", "https://café.example/déjà?q=é"));

        var response = await Client.GetAsync("/cafe");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal(
            "https://xn--caf-dma.example/d%C3%A9j%C3%A0?q=%C3%A9",
            response.Headers.GetValues("Location").Single());
    }

    [Fact]
    public async Task Returns_not_found_for_unknown_code()
    {
        var response = await Client.GetAsync("/missing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Returns_gone_for_expired_link()
    {
        var link = await CreateAsync(Request("old", expiresAt: DateTime.UtcNow.AddMinutes(-1)));

        var response = await Client.GetAsync("/old");

        Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
        link = await GetAsync(link.Id);
        Assert.False(link.IsActive);
        Assert.Equal(0, link.ClickCount);
    }

    [Fact]
    public async Task Stops_at_limit_when_clicks_arrive_together()
    {
        var link = await CreateAsync(Request("few", clickLimit: 20));

        var responses = await Task.WhenAll(Enumerable.Range(0, 50).Select(_ => Client.GetAsync("/few")));

        Assert.Equal(20, responses.Count(r => r.StatusCode == HttpStatusCode.Found));
        Assert.Equal(30, responses.Count(r => r.StatusCode == HttpStatusCode.Gone));
        link = await GetAsync(link.Id);
        Assert.Equal(20, link.ClickCount);
        Assert.Equal(20, link.DailyClicks.Sum(c => c.Count));
        Assert.False(link.IsActive);
    }

    [Fact]
    public async Task Opens_the_page_with_the_missing_name()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/gym");
        request.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,*/*;q=0.8");

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/#new=gym", response.Headers.Location?.OriginalString);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Empty(await GetCodesAsync());
    }
}
