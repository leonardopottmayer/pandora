using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

/// <summary>A collection and what its transactions add up to, one total per currency.</summary>
public sealed record CollectionDto(
    Guid Id, string Name, string? Color, int TransactionCount, IReadOnlyList<CollectionTotalDto> Totals)
{
    /// <summary>A collection that was just created, with nothing in it.</summary>
    public static CollectionDto Empty(Collection c) => new(c.Id, c.Name, c.Color, 0, []);
}
