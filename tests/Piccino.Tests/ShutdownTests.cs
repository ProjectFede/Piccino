using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Piccino.Tests;

public class ShutdownTests
{
    [Fact]
    public async Task Stops_only_with_put()
    {
        using var factory = new PiccinoFactory();
        using var client = factory.CreateApiClient();
        var stopping = factory.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;

        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await client.GetAsync("/api/shutdown")).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await client.PostAsync("/api/shutdown", null)).StatusCode);
        Assert.False(stopping.IsCancellationRequested);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync("/api/shutdown", null)).StatusCode);
        Assert.True(stopping.IsCancellationRequested);
    }
}
