using Microsoft.AspNetCore.Mvc;
using Piccino.Services;

namespace Piccino.Controllers;

[ApiController]
public class RedirectController(LinkService links, GroupService groups) : ControllerBase
{
    [HttpGet("/{code:regex(^[[a-zA-Z0-9-]]+$)}")]
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> Open(string code)
    {
        var result = await links.RegisterClickAsync(code);
        if (result.Outcome == ClickOutcome.Registered)
        {
            return Redirect(result.TargetUrl!);
        }

        if (result.Outcome == ClickOutcome.Expired)
        {
            return Problem(
                statusCode: StatusCodes.Status410Gone,
                title: "Link expired",
                detail: $"/{code} has expired or reached its click limit.");
        }

        if (await groups.FindAsync(code) is { } group)
        {
            return Redirect($"/#group={group.Id}");
        }

        return Request.Headers.Accept.ToString().Contains("text/html")
            ? Redirect($"/#new={code}")
            : Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Link not found",
                detail: $"/{code} does not exist.");
    }
}
