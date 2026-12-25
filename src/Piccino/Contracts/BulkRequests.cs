using System.ComponentModel.DataAnnotations;

namespace Piccino.Contracts;

public record DeleteLinksRequest(
    [Required(ErrorMessage = "Seleziona almeno un link.")]
    [MinLength(1, ErrorMessage = "Seleziona almeno un link.")]
    int[]? Ids);

public record ChangeTagRequest(
    [Required(ErrorMessage = "Seleziona almeno un link.")]
    [MinLength(1, ErrorMessage = "Seleziona almeno un link.")]
    int[]? Ids,
    int? TagId);
