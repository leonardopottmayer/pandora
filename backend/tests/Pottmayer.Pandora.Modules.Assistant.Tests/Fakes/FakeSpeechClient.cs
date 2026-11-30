using Pottmayer.Tars.Ai.Speech.Abstractions;
using Pottmayer.Tars.Ai.Speech.Abstractions.Models;

namespace Pottmayer.Pandora.Modules.Assistant.Tests.Fakes;

/// <summary>A speech provider with two voices that records the last request and returns a few bytes of "audio".</summary>
internal sealed class FakeSpeechClient : ISpeechClient, ISpeechClientFactory
{
    public IReadOnlyList<SpeechVoice> Voices { get; } = [new("Kore", "feminine", "firm"), new("Charon", "masculine", "informative")];

    public SpeechRequest? LastRequest { get; private set; }

    public Task<SpeechAudio> SynthesizeAsync(SpeechRequest request, CancellationToken cancellationToken = default)
    {
        LastRequest = request;
        return Task.FromResult(new SpeechAudio([1, 2, 3], "audio/wav"));
    }

    public ISpeechClient GetClient(string provider) => this;
}
