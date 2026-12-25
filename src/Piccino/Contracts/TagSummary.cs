using Piccino.Models;

namespace Piccino.Contracts;

public record TagSummary(int Id, string Name, TagColor Color, int LinkCount);
