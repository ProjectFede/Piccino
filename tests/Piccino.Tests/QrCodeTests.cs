using System.Net;

namespace Piccino.Tests;

public class QrCodeTests : ApiTest
{
    [Fact]
    public async Task Returns_svg_image()
    {
        var link = await CreateAsync(Request("gh", "https://github.com/ProjectFede"));

        var response = await Client.GetAsync($"/api/links/{link.Id}/qr");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/svg+xml", response.Content.Headers.ContentType?.MediaType);
        Assert.StartsWith("<svg", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Handles_long_urls()
    {
        var longest = await CreateAsync(Request("a", "https://example.com/".PadRight(2048, 'a')));
        var tooLong = await CreateAsync(Request("b", "https://example.com/".PadRight(2048, 'è')));

        Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync($"/api/links/{longest.Id}/qr")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await Client.GetAsync($"/api/links/{tooLong.Id}/qr")).StatusCode);
    }

    [Fact]
    public async Task Returns_not_found_for_unknown_id()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync("/api/links/99/qr")).StatusCode);
    }
}
