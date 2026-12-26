using System.Net;
using System.Net.Http.Json;
using Piccino.Contracts;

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

    [Fact]
    public async Task Turns_start_with_windows_on_and_off()
    {
        var startup = await Client.GetFromJsonAsync<StartupResponse>("/api/startup");
        Assert.Equal(new(OperatingSystem.IsWindows(), false), startup);

        await Client.PutAsync("/api/startup", null);
        startup = await Client.GetFromJsonAsync<StartupResponse>("/api/startup");
        Assert.Equal(OperatingSystem.IsWindows(), startup!.IsEnabled);
        Assert.Equal(OperatingSystem.IsWindows(), File.Exists(StartupPath));

        Assert.Equal(HttpStatusCode.NoContent, (await Client.DeleteAsync("/api/startup")).StatusCode);
        Assert.False(File.Exists(StartupPath));
    }
}
