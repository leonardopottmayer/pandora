using Pottmayer.Pandora.Modules.Assistant.Abstractions;
using Pottmayer.Pandora.Modules.Assistant.Application.Dtos;
using Pottmayer.Pandora.Modules.Assistant.Application.Interpret;
using Pottmayer.Pandora.Modules.Assistant.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Assistant.Application.Queries.GetUsage;

/// <summary>The user's assistant usage this month (in their zone), against their budget.</summary>
public sealed class GetUsageQueryHandler(
    IUnitOfWorkFactory factory,
    IEffectiveTimeZoneResolver timeZones,
    TimeProvider timeProvider)
    : QueryHandlerBase<GetUsageQuery, AssistantUsageDto>
{
    protected override async Task<Result<AssistantUsageDto>> HandleAsync(GetUsageQuery request, CancellationToken ct)
    {
        var userId = request.Input.UserId;
        var zone = await timeZones.ResolveAsync(userId, ct: ct);
        var (month, start) = AssistantBudget.MonthOf(timeProvider.GetUtcNow(), zone);

        var (profile, usage) = await factory.ExecuteAsync(AssistantModule.DatabaseKey, async (context, token) =>
        {
            var profile = await context.AcquireRepository<IAssistantProfileRepository>().FindByUserAsync(userId, token);
            var usage = await context.AcquireRepository<ICommandInvocationRepository>().SumUsageSinceAsync(userId, start, token);
            return (profile, usage);
        }, cancellationToken: ct);

        return Ok(new AssistantUsageDto(
            month, profile?.MonthlyTokenBudget, AssistantBudget.Used(usage),
            usage.PromptTokens, usage.CachedPromptTokens, usage.CompletionTokens, usage.ThinkingTokens, usage.Turns,
            profile?.BudgetOverrideMonth == month));
    }
}
