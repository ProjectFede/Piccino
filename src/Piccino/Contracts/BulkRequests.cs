using System.ComponentModel.DataAnnotations;

namespace Piccino.Contracts;

public record DeleteLinksRequest(
    [Required(ErrorMessage = "Select at least one link.")]
    [MinLength(1, ErrorMessage = "Select at least one link.")]
    int[]? Ids);

public record ChangeTagRequest(
    [Required(ErrorMessage = "Select at least one link.")]
    [MinLength(1, ErrorMessage = "Select at least one link.")]
    int[]? Ids,
    int? TagId);
