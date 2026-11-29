using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Pottmayer.Pandora.Modules.Assistant.Abstractions;
using Pottmayer.Tars.Ai.Chat.DI;
using Pottmayer.Tars.Ai.Chat.Gemini.DI;
using Pottmayer.Tars.Ai.Speech.DI;
using Pottmayer.Tars.Ai.Speech.Gemini.DI;

namespace Pottmayer.Pandora.Modules.Assistant.Infrastructure.DI;

public static class InfrastructureDI
{
    public static IHostApplicationBuilder AddAssistantInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.Services
            .AddOptions<AssistantOptions>()
            .Bind(builder.Configuration.GetSection(AssistantOptions.SectionName));

        // Tars AI transport. The Gemini chat client is selected per call through the keyed factory. No
        // default API key is configured: each user's key comes from Integrations and is passed on the
        // request (ChatRequest.ApiKey). The options section (Tars:Ai:Chat:Gemini) only carries the base
        // URL and timeout.
        builder.AddTarsAiChatGeminiOptions();
        builder.Services.AddTarsAiChatGeminiHttpClient();
        builder.Services.AddTarsAiChatCompletionClientGemini();
        builder.Services.AddTarsAiClientFactory();

        // Spoken replies: the Gemini TTS models, on the same options and per-user key as the chat.
        builder.Services.AddTarsAiSpeechGeminiHttpClient();
        builder.Services.AddTarsAiSpeechClientGemini();
        builder.Services.AddTarsAiSpeechClientFactory();

        return builder;
    }
}
