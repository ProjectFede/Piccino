namespace Piccino.Models;

public class DailyClicks
{
    public int ShortLinkId { get; set; }
    public DateOnly Date { get; set; }
    public int Count { get; set; }
}
