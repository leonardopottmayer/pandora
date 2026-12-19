using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Drafts;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateLogDraft;

public sealed class CreateLogDraftCommandHandler(
    IUnitOfWorkFactory factory, IEffectiveTimeZoneResolver timeZones, TimeProvider timeProvider)
    : CommandHandlerBase<CreateLogDraftCommand, DraftDto>
{
    protected override async Task<Result<DraftDto>> HandleAsync(CreateLogDraftCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var text = input.Text?.Trim() ?? "";
        var kind = input.Kind ?? "note";
        if (text.Length is 0 or > LogEntry.TextMaxLength || !LogEntryKinds.All.Contains(kind))
            return Fail([CareerErrors.InvalidLogEntry]);
        var occurredOn = input.OccurredOn ?? await timeZones.ResolveTodayAsync(input.UserId, timeProvider.GetUtcNow(), ct);

        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            if (input.ProjectId is { } projectId
                && await ctx.AcquireRepository<IProjectRepository>().FindForUserAsync(projectId, input.UserId, token) is null)
                return Fail([CareerErrors.ProjectNotFound]);

            var draft = Draft.FromAssistant(input.UserId, DraftKinds.LogEntry, DraftPayloads.Write(
                new LogEntryDraft(occurredOn, kind, text, input.ProjectId, input.Technologies)), timeProvider);
            await ctx.AcquireRepository<IDraftRepository>().AddAsync(draft, token);
            return Ok(DraftDto.From(draft));
        }, cancellationToken: ct);
    }
}
