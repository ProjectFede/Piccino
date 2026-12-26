using System.ComponentModel.DataAnnotations;

namespace Piccino.Contracts;

public record ImportRequest(
    [Required(ErrorMessage = "Select at least one link.")]
    [MinLength(1, ErrorMessage = "Select at least one link.")]
    LinkRequest[]? Links);

public record ImportResult(int Added, int Skipped);
