using Microsoft.AspNetCore.Mvc;
using Piccino.Services;

namespace Piccino.Controllers;

[ApiController]
[Route("api/shortcut")]
public class ShortcutController(DesktopShortcut shortcut) : ControllerBase
{
    [HttpGet]
    public bool CanCreate() => shortcut.CanCreate;

    [HttpPut]
    public IActionResult Create()
    {
        if (OperatingSystem.IsWindows() && shortcut.CanCreate)
        {
            shortcut.Create();
        }

        return NoContent();
    }
}
