namespace Pottmayer.Pandora.Modules.Identity.Domain.Entities;

/// <summary>One request made with an API key: what the key did. Written once, never changed.</summary>
public sealed class ApiKeyRequest
{
    public const int OperationMaxLength = 200;
    public const int UserAgentMaxLength = 300;

    public Guid Id { get; private set; }
    public Guid ApiKeyId { get; private set; }
    public Guid UserId { get; private set; }
    public string Method { get; private set; } = string.Empty;

    /// <summary>The route template (<c>GET /api/v{version}/notes/pages/{id}</c>) or, for MCP, the tool.</summary>
    public string Operation { get; private set; } = string.Empty;

    public int Status { get; private set; }
    public int DurationMs { get; private set; }
    public string? Ip { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    private ApiKeyRequest() { }

    public static ApiKeyRequest Record(
        Guid apiKeyId, Guid userId, string method, string operation, int status, int durationMs,
        string? ip, string? userAgent, DateTimeOffset occurredAt)
        => new()
        {
            Id = Guid.CreateVersion7(),
            ApiKeyId = apiKeyId,
            UserId = userId,
            Method = method,
            Operation = Truncate(operation, OperationMaxLength)!,
            Status = status,
            DurationMs = durationMs,
            Ip = ip,
            UserAgent = Truncate(userAgent, UserAgentMaxLength),
            OccurredAt = occurredAt,
        };

    private static string? Truncate(string? value, int max) => value is { Length: > 0 } && value.Length > max ? value[..max] : value;
}
