using Microsoft.AspNetCore.Mvc;
using Piccino.Contracts;
using Piccino.Services;

namespace Piccino.Controllers;

[ApiController]
[Route("api/startup")]
public class StartupController(Shortcuts shortcuts) : ControllerBase
{
    [HttpGet]
    public StartupResponse Get() => new(shortcuts.IsSupported, shortcuts.StartsWithWindows);

    [HttpPut]
    public IActionResult Enable()
    {
        if (OperatingSystem.IsWindows() && shortcuts.IsSupported)
        {
            shortcuts.AddToStartup();
        }

        return NoContent();
    }

    [HttpDelete]
    public IActionResult Disable()
    {
        shortcuts.RemoveFromStartup();
        return NoContent();
    }
}
