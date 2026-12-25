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

    [HttpGet("{id:int}/qr")]
    public async Task<IActionResult> GetQrCode(int id)
    {
        var link = await links.FindAsync(id);
        if (link is null)
        {
            return NotFound();
        }

        var svg = LinkService.CreateQrCode(link);
        return svg is null
            ? Problem(
                statusCode: StatusCodes.Status422UnprocessableEntity,
                title: "Indirizzo troppo lungo",
                detail: "L'indirizzo è troppo lungo per un QR code.")
            : Content(svg, "image/svg+xml");
    }

    [HttpPost]
    public async Task<ActionResult<LinkResponse>> Create(LinkRequest request)
    {
        var (result, link) = await links.CreateAsync(request);
        return result == SaveResult.Saved
            ? CreatedAtAction(nameof(Get), new { id = link.Id }, LinkResponse.From(link))
            : SaveError(result, link.Code);
    }

    [HttpPost("delete")]
    public async Task<IActionResult> DeleteMany(DeleteLinksRequest request)
    {
        var result = await links.DeleteManyAsync(request.Ids!);
        return result == SaveResult.Saved ? NoContent() : SaveError(result);
    }

    [HttpPut("tag")]
    public async Task<IActionResult> ChangeTag(ChangeTagRequest request)
    {
        var result = await links.ChangeTagAsync(request.Ids!, request.TagId);
        return result == SaveResult.Saved ? NoContent() : SaveError(result);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<LinkResponse>> Update(int id, LinkRequest request)
    {
        var link = await links.FindAsync(id);
        if (link is null)
        {
            return NotFound();
        }

        var result = await links.UpdateAsync(link, request);
        return result == SaveResult.Saved ? LinkResponse.From(link) : SaveError(result, link.Code);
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

    private ObjectResult SaveError(SaveResult result, string? code = null) => result switch
    {
        SaveResult.UnknownTag => Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Tag inesistente",
            detail: "Il tag scelto non esiste più. Scegline un altro."),
        SaveResult.UnknownLink => Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Link inesistente",
            detail: "Un link selezionato non esiste più, quindi non è cambiato niente. Riprova."),
        _ => Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Nome già in uso",
            detail: $"/{code} è già in uso. Scegli un altro nome o modifica il link esistente.")
    };
}
