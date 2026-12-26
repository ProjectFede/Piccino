using System.ComponentModel.DataAnnotations;

namespace Piccino.Contracts;

public record GroupRequest(string? Name, int[]? LinkIds = null) : IValidatableObject
{
    public string? Name { get; init; } = string.IsNullOrWhiteSpace(Name) ? null : Name.Trim();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        LinkRequest.CheckCode(Name ?? string.Empty, nameof(Name));
}
