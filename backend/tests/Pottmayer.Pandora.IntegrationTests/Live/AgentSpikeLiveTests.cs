using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Assistant.Abstractions;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands;
using Pottmayer.Pandora.Modules.Assistant.Application.Interpret;
using Pottmayer.Pandora.Modules.Assistant.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Integrations.Abstractions.Ports;
using Pottmayer.Tars.Ai.Chat.Abstractions;
using Pottmayer.Tars.Ai.Chat.Abstractions.Models;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Xunit;
using Xunit.Abstractions;

namespace Pottmayer.Pandora.IntegrationTests.Live;

/// <summary>
/// J0 spike of the agent loop (docs/modules/assistant/en/product-plan.md §5): the real Gemini, the real tool
/// catalog and the real system prompt, but every tool result goes back to the model, which may call tools
/// again until it answers in prose. Calls that would need confirmation are not run; the model is told they
/// are held. It measures steps, tokens (cached and thinking included) and latency per compound request and
/// writes them to a Markdown report (<c>PANDORA_LIVE_REPORT</c>, default in the temp folder). Throwaway: it
/// asserts nothing and the loop it hand-rolls is not the pipeline's.
/// </summary>
[Collection("AssistantLive")]
public sealed class AgentSpikeLiveTests(AssistantLiveFactory factory, ITestOutputHelper output)
{
    private static readonly Guid UserId = Guid.Parse("01a0ea16-af53-7668-b48c-8dcd09860fd5");
    private const int MaxSteps = 8;

    private static readonly string[] Requests =
    [
        "quanto gastei no cartão Nubank este mês? se passou de 2 mil, cria uma tarefa pra revisar os gastos",
        "o que tenho amanhã? cria um lembrete 30 minutos antes de cada compromisso",
        "quais tarefas estão atrasadas? muda o prazo de todas pra sexta",
        "procura nas minhas notas algo sobre o carro e cria uma tarefa com o próximo passo",
        "compara meus gastos de outubro e novembro por categoria e salva um resumo numa nota nova",
    ];

    private const string LoopRules = """

        Multi-step session (overrides the rules above where they differ):
        - Every tool result comes back to you, lists included. Call as many tools as the request needs, one
          after another, using what earlier results told you. Then finish with a short reply in prose.
        - A result {"held": "..."} means the call waits for the user's confirmation: do not repeat it; say in
          the reply what awaits confirmation.
        """;

    [LiveGeminiFact]
    public async Task Compound_requests_run_through_a_tool_loop()
    {
        var report = new StringBuilder($"# Agent spike — {DateTimeOffset.Now:yyyy-MM-dd HH:mm}\n");
        var totals = new List<(string Request, int Steps, TokenUsage Usage, long Ms)>();

        foreach (var request in Requests)
        {
            await factory.ReseedAsync();
            totals.Add(await RunAsync(request, report));
        }

        report.Append("\n## Totals\n\n| Request | Steps | Prompt | Cached | Output | Thinking | ms |\n|---|---|---|---|---|---|---|\n");
        foreach (var (request, steps, u, ms) in totals)
            report.Append($"| {request[..Math.Min(40, request.Length)]}… | {steps} | {u.PromptTokens} | {u.CachedPromptTokens} | {u.CompletionTokens} | {u.ThinkingTokens} | {ms} |\n");

        var path = Environment.GetEnvironmentVariable("PANDORA_LIVE_REPORT")
            ?? Path.Combine(Path.GetTempPath(), "pandora-agent-spike.md");
        await File.WriteAllTextAsync(path, report.ToString());
        output.WriteLine($"Report: {path}");
    }

    private async Task<(string, int, TokenUsage, long)> RunAsync(string request, StringBuilder report)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;

        var profile = await services.GetRequiredService<IUnitOfWorkFactory>().ExecuteAsync(AssistantModule.DatabaseKey,
            async (ctx, token) => await ctx.AcquireRepository<IAssistantProfileRepository>().FindByUserAsync(UserId, token));
        var key = (await services.GetRequiredService<IExternalCredentialProvider>()
            .GetApiKeyAsync(UserId, profile!.ChatAccountId!.Value)).Value!;
        var timeZone = await services.GetRequiredService<IEffectiveTimeZoneResolver>().ResolveAsync(UserId);
        var context = AssistantToolContextResolver.For(UserId, profile, timeZone);
        var tools = services.GetServices<IAssistantTool>().ToDictionary(t => t.Descriptor.Name);
        var client = services.GetRequiredService<IAiChatCompletionClientFactory>().GetClient(profile.ChatProvider);

        var prompt = AssistantSystemPrompt.Build(profile, TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone), timeZone.Id,
            DayOfWeek.Monday, context.Locale, [.. tools.Values.Select(t => t.Descriptor)]) + LoopRules;
        List<ChatMessage> messages = [ChatMessage.System(prompt), ChatMessage.User(request)];
        var definitions = tools.Values.Select(t => new ToolDefinition(t.Descriptor.Name, t.Descriptor.Description, t.Descriptor.ParametersJsonSchema)).ToList();

        report.Append($"\n## {request}\n\n");
        var total = new TokenUsage(0, 0);
        var clock = Stopwatch.StartNew();
        var steps = 0;

        while (steps < MaxSteps)
        {
            steps++;
            var stepClock = Stopwatch.StartNew();
            ChatCompletion completion;
            try
            {
                completion = await client.CompleteAsync(new ChatRequest(profile.ChatModel, messages, definitions, Temperature: 0, ApiKey: key));
            }
            catch (Exception ex)
            {
                report.Append($"- 💥 step {steps}: {ex.GetType().Name}: {ex.Message}\n");
                break;
            }

            var u = completion.Usage;
            total = new TokenUsage(total.PromptTokens + u.PromptTokens, total.CompletionTokens + u.CompletionTokens,
                total.CachedPromptTokens + u.CachedPromptTokens, total.ThinkingTokens + u.ThinkingTokens);
            report.Append($"- step {steps} _({stepClock.ElapsedMilliseconds} ms; prompt {u.PromptTokens}, cached {u.CachedPromptTokens}, out {u.CompletionTokens}, thinking {u.ThinkingTokens})_\n");

            if (completion.ToolCalls.Count == 0)
            {
                report.Append($"\n> 🤖 {completion.Message.Content?.Replace("\n", "\n> ")}\n");
                break;
            }

            messages.Add(completion.Message);
            foreach (var call in completion.ToolCalls)
            {
                var result = await CallAsync(tools, call, context);
                report.Append($"  - 🛠️ `{call.Name}` `{call.Arguments.GetRawText()}` → {result.Replace("\n", " ⏎ ")}\n");
                messages.Add(ChatMessage.Tool(result));
            }
        }

        return (request, steps, total, clock.ElapsedMilliseconds);
    }

    private static async Task<string> CallAsync(Dictionary<string, IAssistantTool> tools, ToolCall call, AssistantToolContext context)
    {
        if (!tools.TryGetValue(call.Name, out var tool))
            return JsonSerializer.Serialize(new { error = $"unknown tool {call.Name}" });
        try
        {
            if (tool.Descriptor.Confirmation is ConfirmationPolicy.Always or ConfirmationPolicy.Required)
                return JsonSerializer.Serialize(new { held = tool.Describe(context, call.Arguments) });

            var outcome = await tool.ExecuteAsync(context, call.Arguments);
            return JsonSerializer.Serialize(new { success = outcome.Success, message = outcome.Message });
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or InvalidOperationException)
        {
            return JsonSerializer.Serialize(new { error = ex.Message });
        }
    }
}
