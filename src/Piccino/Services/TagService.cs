using Microsoft.EntityFrameworkCore;
using Piccino.Contracts;
using Piccino.Data;
using Piccino.Models;

namespace Piccino.Services;

public class TagService(PiccinoDbContext db)
{
    public Task<List<TagSummary>> GetAllAsync() => db.Tags
        .OrderBy(t => t.Name)
        .Select(t => new TagSummary(t.Id, t.Name, t.Color, db.ShortLinks.Count(l => l.TagId == t.Id)))
        .ToListAsync();

    public Task<Tag?> FindAsync(int id) => db.Tags.SingleOrDefaultAsync(t => t.Id == id);

    public async Task<Tag?> CreateAsync(TagRequest request)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Tags.AnyAsync(t => t.Name == request.Name))
        {
            return null;
        }

        var tag = new Tag { Name = request.Name!, Color = request.Color ?? await LeastUsedColorAsync() };
        db.Tags.Add(tag);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return tag;
    }

    public async Task<bool> UpdateAsync(Tag tag, TagRequest request)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Tags.AnyAsync(t => t.Id != tag.Id && t.Name == request.Name))
        {
            return false;
        }

        tag.Name = request.Name!;
        tag.Color = request.Color ?? tag.Color;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id) => await db.Tags.Where(t => t.Id == id).ExecuteDeleteAsync() > 0;

    private async Task<TagColor> LeastUsedColorAsync()
    {
        var usedColors = await db.Tags.Select(t => t.Color).ToListAsync();
        return Enum.GetValues<TagColor>().MinBy(color => usedColors.Count(used => used == color));
    }
}
