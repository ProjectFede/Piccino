using Microsoft.AspNetCore.Mvc;

namespace Piccino.Controllers;

[ApiController]
[Route("api/shutdown")]
public class ShutdownController(IHostApplicationLifetime lifetime) : ControllerBase
{
    [HttpPut]
    public IActionResult Stop()
    {
        lifetime.StopApplication();
        return NoContent();
    }
}
