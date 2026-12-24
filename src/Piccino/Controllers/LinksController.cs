using Microsoft.AspNetCore.Mvc;
using Piccino.Contracts;
using Piccino.Services;

namespace Piccino.Controllers;

[ApiController]
[Route("api/links")]
public class LinksController(LinkService links) : ControllerBase
{
    [HttpGet]
    public Task<List<LinkResponse>> GetAll(string? search, LinkStatus? status, string? tag) =>
        links.GetAllAsync(search, status, tag);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LinkResponse>> Get(int id)
    {
        var link = await links.FindAsync(id);
        return link is null ? NotFound() : LinkResponse.From(link);
    }

    [HttpPost]
    public async Task<ActionResult<LinkResponse>> Create(LinkRequest request)
    {
        var link = await links.CreateAsync(request);
        return link is null
            ? CodeInUse(request.Code)
            : CreatedAtAction(nameof(Get), new { id = link.Id }, LinkResponse.From(link));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<LinkResponse>> Update(int id, LinkRequest request)
    {
        var link = await links.FindAsync(id);
        if (link is null)
        {
            return NotFound();
        }

        return await links.UpdateAsync(link, request) ? LinkResponse.From(link) : CodeInUse(request.Code);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var link = await links.FindAsync(id);
        if (link is null)
        {
            return NotFound();
        }

        await links.DeleteAsync(link);
        return NoContent();
    }

    private ObjectResult CodeInUse(string? code) => Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "Nome già in uso",
        detail: $"/{code} è già in uso. Scegli un altro nome o modifica il link esistente.");
}
