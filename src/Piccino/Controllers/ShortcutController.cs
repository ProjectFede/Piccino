using Microsoft.AspNetCore.Mvc;
using Piccino.Services;

namespace Piccino.Controllers;

[ApiController]
[Route("api/shortcut")]
public class ShortcutController(Shortcuts shortcuts) : ControllerBase
{
    [HttpGet]
    public bool CanCreate() => shortcuts.IsSupported && !shortcuts.IsOnDesktop;

    [HttpPut]
    public IActionResult Create()
    {
        if (OperatingSystem.IsWindows() && CanCreate())
        {
            shortcuts.AddToDesktop();
        }

        return NoContent();
    }
}
