using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Assistant.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Assistant.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Assistant.Domain.ValueObjects;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Assistant.Persistence.Repositories;

public sealed class CommandInvocationRepository(IDataContextAccessor accessor)
    : StandardRepository<CommandInvocation, Guid>(accessor), ICommandInvocationRepository
{
    public async Task<IReadOnlyList<CommandInvocation>> ListRecentByUserAsync(
        Guid userId, int limit, CancellationToken ct = default) =>
        await Queryable()
            .Where(i => i.UserId == userId)
            .OrderByDescending(i => i.CreatedAt)
            .Take(limit)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<CommandInvocation>> ListAwaitingConfirmationAsync(
        Guid conversationId, DateTimeOffset now, CancellationToken ct = default) =>
        await Queryable()
            .Where(i => i.ConversationId == conversationId
                        && i.Status == InvocationStatus.PendingConfirmation
                        && i.ExpiresAt > now)
            .OrderBy(i => i.CreatedAt)
            .ToListAsync(ct);

    public async Task<InvocationUsage> SumUsageSinceAsync(Guid userId, DateTimeOffset since, CancellationToken ct = default) =>
        await Queryable()
            .Where(i => i.UserId == userId && i.CreatedAt >= since)
            .GroupBy(_ => 1)
            .Select(g => new InvocationUsage(
                g.Sum(i => (long)i.PromptTokens), g.Sum(i => (long)i.CachedPromptTokens),
                g.Sum(i => (long)i.CompletionTokens), g.Sum(i => (long)i.ThinkingTokens),
                g.Count(i => i.PromptTokens > 0)))
            .FirstOrDefaultAsync(ct) ?? InvocationUsage.None;
}
