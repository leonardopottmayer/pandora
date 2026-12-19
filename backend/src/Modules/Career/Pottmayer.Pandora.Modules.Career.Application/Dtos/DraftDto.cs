using System.Text.Json;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Application.Dtos;

/// <param name="Payload">The proposed fields; their shape depends on the kind (spec §7.1).</param>
public sealed record DraftDto(
    Guid Id, string Kind, JsonElement Payload, string? Ref, Guid? ImportId, string Origin, Guid? MatchId, string Status,
    Guid? ResultId, DateTimeOffset CreatedAt)
{
    public static DraftDto From(Draft d)
    {
        using var payload = JsonDocument.Parse(d.Payload);
        return new(d.Id, d.Kind, payload.RootElement.Clone(), d.Ref, d.ImportId, d.Origin, d.MatchId, d.Status, d.ResultId, d.CreatedAt);
    }
}
