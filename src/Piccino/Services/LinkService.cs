using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Piccino.Contracts;
using Piccino.Data;
using Piccino.Models;

namespace Piccino.Services;

public class LinkService(PiccinoDbContext db)
{
    private const int StatisticsDays = 30;
    private const int GeneratedCodeLength = 5;
    private const string GeneratedCodeCharacters = "abcdefghjkmnpqrstuvwxyz23456789";
    private const int UniqueConstraintError = 2067;

    public async Task<List<LinkResponse>> GetAllAsync(string? search, LinkStatus? status, string? tag)
    {
        var query = LinksWithDetails().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{EscapeLike(search.Trim())}%";
            query = query.Where(l =>
                EF.Functions.Like(l.Code, pattern, "\\")
                || EF.Functions.Like(l.Title, pattern, "\\")
                || EF.Functions.Like(l.TargetUrl, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(tag))
        {
            var tagName = tag.Trim();
            query = query.Where(l => l.Tag!.Name == tagName);
        }

        var links = await query
            .OrderByDescending(l => l.ClickCount)
            .ThenByDescending(l => l.Id)
            .ToListAsync();

        return [.. links
            .Select(LinkResponse.From)
            .Where(l => status is null || l.IsActive == (status == LinkStatus.Active))];
    }

    public Task<ShortLink?> FindAsync(int id) => LinksWithDetails().SingleOrDefaultAsync(l => l.Id == id);

    public async Task<ShortLink?> CreateAsync(LinkRequest request)
    {
        var link = new ShortLink
        {
            Code = request.Code ?? await GenerateCodeAsync(),
            TargetUrl = request.TargetUrl!,
            Title = request.TargetUrl!,
            CreatedAt = DateTime.UtcNow
        };
        db.ShortLinks.Add(link);

        return await SaveAsync(link, request) ? link : null;
    }

    public Task<bool> UpdateAsync(ShortLink link, LinkRequest request)
    {
        link.Code = request.Code ?? link.Code;
        return SaveAsync(link, request);
    }

    public async Task DeleteAsync(ShortLink link)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.ShortLinks.Where(l => l.Id == link.Id).ExecuteDeleteAsync();
        await DeleteUnusedTagsAsync();
        await transaction.CommitAsync();
    }

    public async Task<ClickResult> RegisterClickAsync(string code)
    {
        var link = await db.ShortLinks.AsNoTracking().SingleOrDefaultAsync(l => l.Code == code);
        if (link is null)
        {
            return new(ClickOutcome.NotFound);
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        var now = DateTime.UtcNow;
        var updated = await db.ShortLinks
            .Where(l => l.Id == link.Id
                && (l.ExpiresAt == null || l.ExpiresAt > now)
                && (l.ClickLimit == null || l.ClickCount < l.ClickLimit))
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.ClickCount, l => l.ClickCount + 1));
        if (updated == 0)
        {
            return new(ClickOutcome.Expired);
        }

        var today = DateOnly.FromDateTime(DateTime.Now);
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO DailyClicks (ShortLinkId, Date, Count) VALUES ({link.Id}, {today}, 1)
            ON CONFLICT (ShortLinkId, Date) DO UPDATE SET Count = Count + 1
            """);
        await transaction.CommitAsync();

        return new(ClickOutcome.Registered, ToAsciiUrl(link.TargetUrl));
    }

    private IQueryable<ShortLink> LinksWithDetails()
    {
        var firstDay = DateOnly.FromDateTime(DateTime.Now).AddDays(1 - StatisticsDays);
        return db.ShortLinks
            .Include(l => l.Tag)
            .Include(l => l.DailyClicks.Where(c => c.Date >= firstDay));
    }

    private async Task<bool> SaveAsync(ShortLink link, LinkRequest request)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        if (await db.ShortLinks.AnyAsync(l => l.Id != link.Id && l.Code == link.Code))
        {
            return false;
        }

        link.TargetUrl = request.TargetUrl!;
        link.Title = request.Title ?? new Uri(request.TargetUrl!).Host;
        link.ExpiresAt = request.ExpiresAt?.ToUniversalTime();
        link.ClickLimit = request.ClickLimit;
        link.Tag = request.Tag is null
            ? null
            : await db.Tags.SingleOrDefaultAsync(t => t.Name == request.Tag) ?? new Tag { Name = request.Tag };

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqliteException { SqliteExtendedErrorCode: UniqueConstraintError })
        {
            return false;
        }

        await DeleteUnusedTagsAsync();
        await transaction.CommitAsync();
        return true;
    }

    private Task<int> DeleteUnusedTagsAsync() =>
        db.Tags.Where(t => !db.ShortLinks.Any(l => l.TagId == t.Id)).ExecuteDeleteAsync();

    private async Task<string> GenerateCodeAsync()
    {
        string code;
        do
        {
            code = RandomNumberGenerator.GetString(GeneratedCodeCharacters, GeneratedCodeLength);
        }
        while (await db.ShortLinks.AnyAsync(l => l.Code == code));

        return code;
    }

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private static string ToAsciiUrl(string url)
    {
        var uri = new Uri(url);
        return new UriBuilder(uri) { Host = uri.IdnHost }.Uri.AbsoluteUri;
    }
}
