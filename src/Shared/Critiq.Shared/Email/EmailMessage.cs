namespace Critiq.Shared.Email;

/// <summary>A single outbound email. Bodies are optional but at least one should be set.</summary>
public sealed record EmailMessage
{
    public required IReadOnlyList<string> To { get; init; }
    public IReadOnlyList<string> Cc { get; init; } = [];
    public IReadOnlyList<string> Bcc { get; init; } = [];
    public required string Subject { get; init; }
    public string? HtmlBody { get; init; }
    public string? TextBody { get; init; }
    public string? ReplyTo { get; init; }
}
