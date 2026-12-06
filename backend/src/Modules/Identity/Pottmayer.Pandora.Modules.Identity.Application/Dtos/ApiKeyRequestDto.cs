using Pottmayer.Pandora.Modules.Identity.Domain.Entities;

namespace Pottmayer.Pandora.Modules.Identity.Application.Dtos;

/// <summary>One row of a key's usage log.</summary>
public sealed record ApiKeyRequestDto(
    string Method, string Operation, int Status, int DurationMs, string? Ip, string? UserAgent, DateTimeOffset OccurredAt)
{
    public static ApiKeyRequestDto From(ApiKeyRequest r) =>
        new(r.Method, r.Operation, r.Status, r.DurationMs, r.Ip, r.UserAgent, r.OccurredAt);
}
