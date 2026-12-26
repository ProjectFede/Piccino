namespace Piccino.Models;

public class LinkGroup
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public List<ShortLink> Links { get; set; } = [];
}
