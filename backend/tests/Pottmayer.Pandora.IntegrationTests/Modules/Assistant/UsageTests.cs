using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Assistant.Abstractions;
using Pottmayer.Pandora.Modules.Assistant.Application.Queries.GetUsage;
using Pottmayer.Pandora.Modules.Assistant.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Assistant.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Assistant.Domain.ValueObjects;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Assistant;

/// <summary>The month's usage is summed in SQL from the turns' first rows; a user with none gets zeros.</summary>
[Collection("Integration")]
public sealed class UsageTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private readonly Guid _userId = Guid.NewGuid();

    public Task InitializeAsync() => factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task This_months_tokens_are_summed_per_user()
    {
        Assert.Equal(0, (await UsageAsync()).Used);

        await RecordAsync(prompt: 1000, cached: 800, completion: 50, thinking: 300);
        await RecordAsync(prompt: 0, cached: 0, completion: 0, thinking: 0); // a later row of the same turn
        await RecordAsync(prompt: 2000, cached: 0, completion: 100, thinking: 0);

        var usage = await UsageAsync();
        Assert.Equal(3450, usage.Used);
        Assert.Equal((3000L, 800L, 150L, 300L, 2), (usage.PromptTokens, usage.CachedPromptTokens, usage.CompletionTokens, usage.ThinkingTokens, usage.Turns));
    }

    private async Task<Pottmayer.Pandora.Modules.Assistant.Application.Dtos.AssistantUsageDto> UsageAsync()
    {
        using var scope = factory.Services.CreateScope();
        return (await scope.ServiceProvider.GetRequiredService<ISender>()
            .Send(new GetUsageQuery(new GetUsageInput(_userId)), CancellationToken.None)).Value!;
    }

    private async Task RecordAsync(int prompt, int cached, int completion, int thinking)
    {
        using var scope = factory.Services.CreateScope();
        var time = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        await scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().ExecuteAsync(AssistantModule.DatabaseKey, async (context, ct) =>
        {
            var conversation = Conversation.Start(_userId, time);
            await context.AcquireRepository<IConversationRepository>().AddAsync(conversation, ct);
            await context.AcquireRepository<ICommandInvocationRepository>().AddAsync(CommandInvocation.Create(
                _userId, conversation.Id, "x", "list_tasks", "{}", InvocationStatus.Executed, "ok", null, "gemini", "test",
                1, prompt, completion, null, time, thinkingTokens: thinking, cachedPromptTokens: cached,
                sentDomain: "agenda", sentItems: 3), ct);
            return true;
        }, cancellationToken: CancellationToken.None);
    }
}
