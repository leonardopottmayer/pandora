using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Pottmayer.Pandora.Modules.Assistant.Abstractions;
using Pottmayer.Pandora.Modules.Assistant.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Integrations.Abstractions.Ports;
using Pottmayer.Tars.Ai.Chat.Abstractions;
using Pottmayer.Tars.Ai.Chat.Abstractions.Models;
using Pottmayer.Tars.Ai.Speech.Abstractions;
using Pottmayer.Tars.Ai.Speech.Abstractions.Models;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Xunit;
using Xunit.Abstractions;

namespace Pottmayer.Pandora.IntegrationTests.Live;

/// <summary>
/// Speaks through the real Gemini TTS with the seeded user's key: lists the TTS models the key can use and
/// writes a sentence in two voices and two styles as WAV files next to the report (<c>PANDORA_LIVE_REPORT</c>
/// folder, default the temp folder), to be listened to, and transcribes each back so the report shows what
/// was actually said. Asserts only that audio came back.
/// </summary>
[Collection("AssistantLive")]
public sealed class SpeechLiveTests(AssistantLiveFactory factory, ITestOutputHelper output)
{
    private static readonly Guid UserId = Guid.Parse("01a0ea16-af53-7668-b48c-8dcd09860fd5");

    [LiveGeminiFact]
    public async Task Speaks_a_sentence_in_two_voices()
    {
        await factory.ReseedAsync();
        await using var scope = factory.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var profile = await services.GetRequiredService<IUnitOfWorkFactory>().ExecuteAsync(AssistantModule.DatabaseKey,
            async (ctx, token) => await ctx.AcquireRepository<IAssistantProfileRepository>().FindByUserAsync(UserId, token));
        var key = (await services.GetRequiredService<IExternalCredentialProvider>()
            .GetApiKeyAsync(UserId, profile!.ChatAccountId!.Value)).Value!;

        using (var http = new HttpClient { BaseAddress = new Uri("https://generativelanguage.googleapis.com/") })
        {
            http.DefaultRequestHeaders.Add("x-goog-api-key", key);
            var models = await http.GetFromJsonAsync<JsonElement>("v1beta/models?pageSize=1000");
            foreach (var model in models.GetProperty("models").EnumerateArray())
                if (model.GetProperty("name").GetString() is { } name && name.Contains("tts", StringComparison.OrdinalIgnoreCase))
                    output.WriteLine($"TTS model: {name}");
        }

        var speechModel = services.GetRequiredService<IOptions<AssistantOptions>>().Value.SpeechModel;
        var client = services.GetRequiredService<ISpeechClientFactory>().GetClient("gemini");
        var folder = Path.GetDirectoryName(Environment.GetEnvironmentVariable("PANDORA_LIVE_REPORT")) ?? Path.GetTempPath();

        foreach (var (voice, style) in new[]
                 {
                     ("Charon", "Accent: native Brazilian Portuguese, with natural Brazilian pronunciation and rhythm.\nStyle: dry, deadpan sarcasm, like a witty AI butler."),
                     ("Kore", "Accent: native Brazilian Portuguese, with natural Brazilian pronunciation and rhythm.\nStyle: relaxed and friendly, like a close friend chatting."),
                 })
        {
            var started = DateTime.UtcNow;
            var audio = await client.SynthesizeAsync(new SpeechRequest(speechModel,
                "Você gastou dois mil setecentos e doze reais no Nubank este mês. Criei a tarefa pra revisar, chefe.",
                voice, style, key, "pt-BR"));
            var path = Path.Combine(folder, $"pandora-speech-{voice}.wav");
            await File.WriteAllBytesAsync(path, audio.Data);
            output.WriteLine($"{voice}: {audio.Data.Length} bytes ({(audio.Data.Length - 44) / 48000.0:F1} s of audio) in {(DateTime.UtcNow - started).TotalMilliseconds:F0} ms → {path}");

            // What was actually said: the style must shape the voice, never be read aloud.
            var heard = await services.GetRequiredService<IAiChatCompletionClientFactory>().GetClient("gemini").CompleteAsync(
                new ChatRequest(profile.ChatModel, [ChatMessage.User("Transcribe this audio verbatim.", new ChatAttachment(audio.Data, "audio/wav"))],
                    Temperature: 0, ApiKey: key));
            output.WriteLine($"{voice} said: {heard.Message.Content}");
            Assert.True(audio.Data.Length > 44);
        }
    }
}
