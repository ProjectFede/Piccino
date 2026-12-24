using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Piccino.Contracts;

public partial record LinkRequest(
    string? TargetUrl,
    string? Code,
    string? Title,
    string? Tag,
    DateTime? ExpiresAt,
    int? ClickLimit) : IValidatableObject
{
    private static readonly string[] ReservedCodes = ["api", "openapi", "scalar"];

    public string? TargetUrl { get; init; } = Clean(TargetUrl);
    public string? Code { get; init; } = Clean(Code);
    public string? Title { get; init; } = Clean(Title);
    public string? Tag { get; init; } = Clean(Tag);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (TargetUrl is null || TargetUrl.Length > 2048
            || !Uri.TryCreate(TargetUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            yield return new("Inserisci un indirizzo valido che inizia con http:// o https://.", [nameof(TargetUrl)]);
        }

        if (Code is not null && !CodePattern().IsMatch(Code))
        {
            yield return new("Il nome breve può avere da 1 a 30 lettere, numeri o trattini.", [nameof(Code)]);
        }
        else if (ReservedCodes.Contains(Code, StringComparer.OrdinalIgnoreCase))
        {
            yield return new($"/{Code} è riservato a Piccino. Scegli un altro nome.", [nameof(Code)]);
        }

        if (Title?.Length > 200)
        {
            yield return new("Il titolo può avere al massimo 200 caratteri.", [nameof(Title)]);
        }

        if (Tag?.Length > 30)
        {
            yield return new("Il tag può avere al massimo 30 caratteri.", [nameof(Tag)]);
        }

        if (ClickLimit < 1)
        {
            yield return new("Il limite di clic deve essere almeno 1.", [nameof(ClickLimit)]);
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    [GeneratedRegex(@"^[a-zA-Z0-9-]{1,30}\z")]
    private static partial Regex CodePattern();
}
