using Microsoft.AspNetCore.Mvc;
using Piccino.Contracts;
using Piccino.Services;

namespace Piccino.Controllers;

[ApiController]
[Route("api/groups")]
public class GroupsController(GroupService groups) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<GroupResponse>> GetAll() => (await groups.GetAllAsync()).Select(GroupResponse.From);

    [HttpPost]
    public async Task<ActionResult<GroupResponse>> Create(GroupRequest request)
    {
        var (result, group) = await groups.CreateAsync(request);
        return result == SaveResult.Saved
            ? StatusCode(StatusCodes.Status201Created, GroupResponse.From(group))
            : SaveError(result, request.Name);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<GroupResponse>> Update(int id, GroupRequest request)
    {
        var group = await groups.FindAsync(id);
        if (group is null)
        {
            return NotFound();
        }

        var result = await groups.UpdateAsync(group, request);
        return result == SaveResult.Saved ? GroupResponse.From(group) : SaveError(result, request.Name);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) => await groups.DeleteAsync(id) ? NoContent() : NotFound();

    [HttpPut("{id:int}/open")]
    public async Task<ActionResult<GroupOpened>> Open(int id)
    {
        var group = await groups.FindAsync(id);
        return group is null ? NotFound() : await groups.OpenAsync(group, Request.Host.Port);
    }

    private ObjectResult SaveError(SaveResult result, string? name) => result == SaveResult.UnknownLink
        ? Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Link not found",
            detail: "One of the selected links no longer exists, so nothing was changed. Try again.")
        : Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Name already in use",
            detail: $"/{name} is already in use. Choose another name.");
}
