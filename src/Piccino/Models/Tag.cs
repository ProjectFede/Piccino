namespace Piccino.Models;

public class Tag
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public TagColor Color { get; set; }
}
