using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Piccino.Contracts;
using Piccino.Data;
using Piccino.Models;
using QRCoder;
using QRCoder.Exceptions;

namespace Piccino.Services;

public class LinkService(PiccinoDbContext db)
{
    private const int StatisticsDays = 30;
    private const int MaxSuggestedLength = 24;
    private const int UniqueConstraintError = 2067;

    private static readonly string[] SecondLevelDomains = ["ac", "co", "com", "edu", "gov", "net", "org"];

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

    public async Task<(SaveResult Result, ShortLink Link)> CreateAsync(LinkRequest request)
    {
        var link = new ShortLink
        {
            Code = string.Empty,
            TargetUrl = request.TargetUrl!,
            Title = request.TargetUrl!,
            CreatedAt = DateTime.UtcNow
        };
        db.ShortLinks.Add(link);

        return (await SaveAsync(link, request), link);
    }

    public async Task<ImportResult> ImportAsync(LinkRequest[] requests)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var knownUrls = await db.ShortLinks.Select(l => l.TargetUrl).ToHashSetAsync();
        var added = 0;

        foreach (var request in requests.Where(r => knownUrls.Add(r.TargetUrl!)))
        {
            db.ShortLinks.Add(new()
            {
                Code = await GenerateCodeAsync(request.TargetUrl!),
                TargetUrl = request.TargetUrl!,
                Title = request.Title ?? new Uri(request.TargetUrl!).Host,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            added++;
        }

        await transaction.CommitAsync();
        return new(added, requests.Length - added);
    }

    public Task<SaveResult> UpdateAsync(ShortLink link, LinkRequest request) => SaveAsync(link, request);

    public Task DeleteAsync(ShortLink link) => db.ShortLinks.Where(l => l.Id == link.Id).ExecuteDeleteAsync();

    public async Task<SaveResult> DeleteManyAsync(int[] ids)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var deleted = await db.ShortLinks.Where(l => ids.Contains(l.Id)).ExecuteDeleteAsync();
        if (deleted != ids.Distinct().Count())
        {
            return SaveResult.UnknownLink;
        }

        await transaction.CommitAsync();
        return SaveResult.Saved;
    }

    public async Task<SaveResult> ChangeTagAsync(int[] ids, int? tagId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (tagId is not null && !await db.Tags.AnyAsync(t => t.Id == tagId))
        {
            return SaveResult.UnknownTag;
        }

        var updated = await db.ShortLinks
            .Where(l => ids.Contains(l.Id))
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.TagId, tagId));
        if (updated != ids.Distinct().Count())
        {
            return SaveResult.UnknownLink;
        }

        await transaction.CommitAsync();
        return SaveResult.Saved;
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

    public static string? CreateQrCode(ShortLink link)
    {
        try
        {
            using var data = QRCodeGenerator.GenerateQrCode(ToAsciiUrl(link.TargetUrl), QRCodeGenerator.ECCLevel.L);
            using var svg = new SvgQRCode(data);
            return svg.GetGraphic(4, "#000000", "#ffffff", sizingMode: SvgQRCode.SizingMode.ViewBoxAttribute);
        }
        catch (DataTooLongException)
        {
            return null;
        }
    }

    private IQueryable<ShortLink> LinksWithDetails()
    {
        var firstDay = DateOnly.FromDateTime(DateTime.Now).AddDays(1 - StatisticsDays);
        return db.ShortLinks
            .Include(l => l.Tag)
            .Include(l => l.DailyClicks.Where(c => c.Date >= firstDay));
    }

    private async Task<SaveResult> SaveAsync(ShortLink link, LinkRequest request)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        link.Code = request.Code ?? (link.Id == 0 ? await GenerateCodeAsync(request.TargetUrl!) : link.Code);
        if (await db.IsNameUsedAsync(link.Code, linkId: link.Id))
        {
            return SaveResult.CodeInUse;
        }

        link.Tag = await db.Tags.SingleOrDefaultAsync(t => t.Id == request.TagId);
        if (request.TagId is not null && link.Tag is null)
        {
            return SaveResult.UnknownTag;
        }

        link.TargetUrl = request.TargetUrl!;
        link.Title = request.Title ?? new Uri(request.TargetUrl!).Host;
        link.ExpiresAt = request.ExpiresAt?.ToUniversalTime();
        link.ClickLimit = request.ClickLimit;

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqliteException { SqliteExtendedErrorCode: UniqueConstraintError })
        {
            return SaveResult.CodeInUse;
        }

        await transaction.CommitAsync();
        return SaveResult.Saved;
    }

    private async Task<string> GenerateCodeAsync(string url)
    {
        var names = SuggestNames(new Uri(url));
        var numbered = Enumerable.Range(2, int.MaxValue - 2).Select(number => $"{names[0]}-{number}");

        foreach (var code in names.Concat(numbered))
        {
            if (!LinkRequest.ReservedCodes.Contains(code) && !await db.IsNameUsedAsync(code))
            {
                return code;
            }
        }

        throw new InvalidOperationException("No short name available.");
    }

    private static string[] SuggestNames(Uri uri)
    {
        if (uri.HostNameType != UriHostNameType.Dns)
        {
            return [ToCode(uri.Host)];
        }

        var labels = uri.IdnHost.ToLowerInvariant().Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (labels.Length > 1 && labels[0] == "www")
        {
            labels = labels[1..];
        }

        var siteIndex = Math.Max(0, labels.Length - 2);
        if (siteIndex > 0 && SecondLevelDomains.Contains(labels[siteIndex]))
        {
            siteIndex--;
        }

        var site = ToCode(labels[siteIndex]);
        return siteIndex == 0 ? [site] : [site, ToCode($"{site}-{labels[siteIndex - 1]}")];
    }

    private static string ToCode(string value)
    {
        var characters = value.Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-').ToArray();
        var code = new string(characters).Trim('-');
        return code.Length > MaxSuggestedLength ? code[..MaxSuggestedLength].TrimEnd('-') : code;
    }

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private static string ToAsciiUrl(string url)
    {
        var uri = new Uri(url);
        return new UriBuilder(uri) { Host = uri.IdnHost }.Uri.AbsoluteUri;
    }
}
