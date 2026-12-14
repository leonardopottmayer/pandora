using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetTopics;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.SuggestTopics;

public sealed class SuggestTopicsCommandHandler(ISender sender, ITextCompletion completion)
    : CommandHandlerBase<SuggestTopicsCommand, IReadOnlyList<TopicSuggestionDto>>
{
    protected override async Task<Result<IReadOnlyList<TopicSuggestionDto>>> HandleAsync(SuggestTopicsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var topics = await sender.Send(new GetTopicsQuery(new GetTopicsInput(input.UserId)), ct);
        if (topics.IsFailure) return Fail([.. topics.Errors]);
        var focus = input.ParentId is { } id ? topics.Value!.FirstOrDefault(t => t.Id == id) : null;
        if (input.ParentId is not null && focus is null) return Fail([StudyErrors.TopicNotFound]);

        var reply = await completion.CompleteAsync(input.UserId, Trails.SuggestInstruction, Trails.SuggestInput(topics.Value!, focus), ct);
        if (reply.IsFailure) return Fail([.. reply.Errors]);
        var suggestions = Trails.ParseSuggestions(reply.Value!, topics.Value!.Select(t => t.Name));
        return suggestions is null or { Count: 0 } ? Fail([StudyErrors.InvalidSuggestions]) : Ok(suggestions);
    }
}
