using Microsoft.EntityFrameworkCore;
using Piccino.Contracts;
using Piccino.Data;
using Piccino.Models;

namespace Piccino.Services;

public class GroupService(PiccinoDbContext db, LinkService links, Browser browser)
{
    public Task<List<LinkGroup>> GetAllAsync() =>
        db.Groups.AsNoTracking().Include(g => g.Links).OrderBy(g => g.Name).ToListAsync();

    public Task<LinkGroup?> FindAsync(int id) => db.Groups.Include(g => g.Links).SingleOrDefaultAsync(g => g.Id == id);

    public Task<LinkGroup?> FindAsync(string name) => db.Groups.AsNoTracking().SingleOrDefaultAsync(g => g.Name == name);

    public async Task<(SaveResult Result, LinkGroup Group)> CreateAsync(GroupRequest request)
    {
        var group = new LinkGroup { Name = request.Name! };
        db.Groups.Add(group);
        return (await UpdateAsync(group, request), group);
    }

    public async Task<SaveResult> UpdateAsync(LinkGroup group, GroupRequest request)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.IsNameUsedAsync(request.Name!, groupId: group.Id))
        {
            return SaveResult.CodeInUse;
        }

        var ids = (request.LinkIds ?? []).Distinct().ToArray();
        var chosen = await db.ShortLinks.Where(l => ids.Contains(l.Id)).ToListAsync();
        if (chosen.Count != ids.Length)
        {
            return SaveResult.UnknownLink;
        }

        group.Name = request.Name!;
        group.Links = chosen;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return SaveResult.Saved;
    }

    public async Task<bool> DeleteAsync(int id) => await db.Groups.Where(g => g.Id == id).ExecuteDeleteAsync() > 0;

    public async Task<GroupOpened> OpenAsync(LinkGroup group, int? ownPort)
    {
        var opened = 0;
        foreach (var link in group.Links.OrderBy(l => l.Id).Where(l => !IsOwnPage(l.TargetUrl, ownPort)))
        {
            var click = await links.RegisterClickAsync(link.Code);
            if (click.Outcome == ClickOutcome.Registered)
            {
                browser.OpenPage(click.TargetUrl!);
                opened++;
            }
        }

        return new(opened, group.Links.Count - opened);
    }

    private static bool IsOwnPage(string url, int? ownPort)
    {
        var uri = new Uri(url);
        return uri.IsLoopback && uri.Port == ownPort;
    }
}
