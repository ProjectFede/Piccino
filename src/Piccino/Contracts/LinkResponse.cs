using Piccino.Models;

namespace Piccino.Contracts;

public record TagResponse(int Id, string Name);

public record DailyClicksResponse(DateOnly Date, int Count);

public record LinkResponse(
    int Id,
    string Code,
    string TargetUrl,
    string Title,
    DateTime CreatedAt,
    DateTime? ExpiresAt,
    int? ClickLimit,
    int ClickCount,
    bool IsActive,
    TagResponse? Tag,
    IReadOnlyList<DailyClicksResponse> DailyClicks)
{
    public static LinkResponse From(ShortLink link) => new(
        link.Id,
        link.Code,
        link.TargetUrl,
        link.Title,
        link.CreatedAt,
        link.ExpiresAt,
        link.ClickLimit,
        link.ClickCount,
        (link.ExpiresAt is null || link.ExpiresAt > DateTime.UtcNow)
            && (link.ClickLimit is null || link.ClickCount < link.ClickLimit),
        link.Tag is null ? null : new(link.Tag.Id, link.Tag.Name),
        [.. link.DailyClicks.OrderBy(c => c.Date).Select(c => new DailyClicksResponse(c.Date, c.Count))]);
}
