namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

/// <summary>A statement's total in its reference month (<c>yyyy-MM</c>), with its status.</summary>
public sealed record StatementTotalDto(Guid StatementId, Guid CardId, string ReferenceMonth, decimal Amount, string Status);
