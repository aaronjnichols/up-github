namespace UnifiedPlatform.Common.Models;

public record UserClaimsDto
{
    public required string Username { get; init; }
    public required List<string> Claims { get; init; }
    public required long CalculatedAtUtc { get; init; }
}
