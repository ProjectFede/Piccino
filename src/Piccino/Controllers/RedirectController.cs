using Microsoft.AspNetCore.Mvc;
using Piccino.Services;

namespace Piccino.Controllers;

[ApiController]
public class RedirectController(LinkService links) : ControllerBase
{
    [HttpGet("/{code:regex(^[[a-zA-Z0-9-]]+$)}")]
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> Open(string code)
    {
        var result = await links.RegisterClickAsync(code);
        return result.Outcome switch
        {
            ClickOutcome.Registered => Redirect(result.TargetUrl!),
            ClickOutcome.Expired => Problem(
                statusCode: StatusCodes.Status410Gone,
                title: "Link scaduto",
                detail: $"/{code} è scaduto o ha raggiunto il limite di clic."),
            _ => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Link non trovato",
                detail: $"/{code} non esiste.")
        };
    }
}
