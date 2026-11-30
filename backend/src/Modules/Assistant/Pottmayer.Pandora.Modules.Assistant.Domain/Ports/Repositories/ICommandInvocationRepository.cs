using Pottmayer.Pandora.Modules.Assistant.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Assistant.Domain.Ports.Repositories;

public interface ICommandInvocationRepository : IStandardRepository<CommandInvocation, Guid>
{
    /// <summary>The user's most recent invocations, newest first, for the audit trail.</summary>
    Task<IReadOnlyList<CommandInvocation>> ListRecentByUserAsync(Guid userId, int limit, CancellationToken ct = default);

    /// <summary>The calls of a conversation still waiting for a Confirm / Cancel at <paramref name="now"/>, oldest first.</summary>
    Task<IReadOnlyList<CommandInvocation>> ListAwaitingConfirmationAsync(Guid conversationId, DateTimeOffset now, CancellationToken ct = default);

    /// <summary>The user's token usage since <paramref name="since"/>, for the monthly budget.</summary>
    Task<InvocationUsage> SumUsageSinceAsync(Guid userId, DateTimeOffset since, CancellationToken ct = default);
}

/// <summary>Summed token usage; <see cref="Turns"/> counts the messages that reached the provider.</summary>
public sealed record InvocationUsage(long PromptTokens, long CachedPromptTokens, long CompletionTokens, long ThinkingTokens, int Turns)
{
    public static readonly InvocationUsage None = new(0, 0, 0, 0, 0);
}
