using System.Net;

namespace Piccino.Tests;

public class ShortcutTests : ApiTest
{
    [Fact]
    public async Task Creates_desktop_shortcut_once()
    {
        var canCreate = await Client.GetStringAsync("/api/shortcut") == "true";

        var response = await Client.PutAsync("/api/shortcut", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(canCreate, File.Exists(ShortcutPath));
        Assert.Equal(OperatingSystem.IsWindows(), canCreate);
        Assert.Equal("false", await Client.GetStringAsync("/api/shortcut"));
    }
}
