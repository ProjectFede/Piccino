using System.ComponentModel.DataAnnotations;
using Piccino.Models;

namespace Piccino.Contracts;

public record Backup(BackupTag[] Tags, BackupLink[] Links, BackupGroup[] Groups);

public record BackupTag(string Name, TagColor Color) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        new TagRequest(Name).Validate(validationContext);
}

public record BackupLink(
    string Code,
    string TargetUrl,
    string Title,
    DateTime CreatedAt,
    DateTime? ExpiresAt,
    int? ClickLimit,
    [Range(0, int.MaxValue)] int ClickCount,
    string? Tag,
    DailyClicksResponse[] DailyClicks) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        new LinkRequest(TargetUrl, null, Title, null, ExpiresAt, ClickLimit)
            .Validate(validationContext)
            .Concat(LinkRequest.CheckCode(Code, nameof(Code)));
}

public record BackupGroup(string Name, string[] Links) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        LinkRequest.CheckCode(Name, nameof(Name));
}
