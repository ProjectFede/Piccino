namespace Piccino.Services;

public enum ClickOutcome
{
    Registered,
    NotFound,
    Expired
}

public record ClickResult(ClickOutcome Outcome, string? TargetUrl = null);
