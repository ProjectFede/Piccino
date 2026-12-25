using Microsoft.AspNetCore.Mvc;
using Piccino.Contracts;
using Piccino.Services;

namespace Piccino.Controllers;

[ApiController]
[Route("api/tags")]
public class TagsController(TagService tags) : ControllerBase
{
    [HttpGet]
    public Task<List<TagSummary>> GetAll() => tags.GetAllAsync();

    [HttpPost]
    public async Task<ActionResult<TagResponse>> Create(TagRequest request)
    {
        var tag = await tags.CreateAsync(request);
        return tag is null
            ? NameInUse(request.Name)
            : StatusCode(StatusCodes.Status201Created, TagResponse.From(tag));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TagResponse>> Update(int id, TagRequest request)
    {
        var tag = await tags.FindAsync(id);
        if (tag is null)
        {
            return NotFound();
        }

        return await tags.UpdateAsync(tag, request) ? TagResponse.From(tag) : NameInUse(request.Name);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) => await tags.DeleteAsync(id) ? NoContent() : NotFound();

    private ObjectResult NameInUse(string? name) => Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "Tag already exists",
        detail: $"The tag \"{name}\" already exists.");
}
