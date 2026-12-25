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
                title: "Link expired",
                detail: $"/{code} has expired or reached its click limit."),
            _ => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Link not found",
                detail: $"/{code} does not exist.")
        };
    }
}
