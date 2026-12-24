namespace Piccino.Tests;

public class ManageLinksTests : ApiTest
{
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
    public async Task Links_share_tag_ignoring_case()
    {
        var first = await CreateAsync(Request("a", tag: "lavoro"));
        var second = await CreateAsync(Request("b", tag: "LAVORO"));

        Assert.Equal(first.Tag, second.Tag);
    }
}
