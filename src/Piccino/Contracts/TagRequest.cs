using System.ComponentModel.DataAnnotations;
using Piccino.Models;

namespace Piccino.Contracts;

public record TagRequest(string? Name, TagColor? Color = null) : IValidatableObject
{
    public string? Name { get; init; } = string.IsNullOrWhiteSpace(Name) ? null : Name.Trim();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Name is null || Name.Length > 30)
        {
            yield return new("The tag name must have 1 to 30 characters.", [nameof(Name)]);
        }
    }
}
