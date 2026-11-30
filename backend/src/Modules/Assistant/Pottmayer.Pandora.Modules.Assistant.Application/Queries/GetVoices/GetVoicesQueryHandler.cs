using Pottmayer.Pandora.Modules.Assistant.Application.Dtos;
using Pottmayer.Tars.Ai.Speech.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Assistant.Application.Queries.GetVoices;

/// <summary>The voices the assistant can speak with, for the settings screen.</summary>
public sealed class GetVoicesQueryHandler(ISpeechClientFactory speech) : QueryHandlerBase<GetVoicesQuery, IReadOnlyList<VoiceDto>>
{
    protected override Task<Result<IReadOnlyList<VoiceDto>>> HandleAsync(GetVoicesQuery request, CancellationToken ct) =>
        Task.FromResult(Ok((IReadOnlyList<VoiceDto>)speech.GetClient(AssistantDefaults.Provider).Voices
            .Select(v => new VoiceDto(v.Name, v.Gender, v.Character)).ToList()));
}
