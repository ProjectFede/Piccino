namespace Piccino.Models;

public class ShortLink
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public required string TargetUrl { get; set; }
    public required string Title { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public int? ClickLimit { get; set; }
    public int ClickCount { get; set; }
    public int? TagId { get; set; }
    public Tag? Tag { get; set; }
    public List<DailyClicks> DailyClicks { get; set; } = [];
}
