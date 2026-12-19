using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Achievements;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.WriteAchievement;

public sealed class WriteAchievementCommandHandler(IUnitOfWorkFactory factory, ITextCompletion textCompletion)
    : CommandHandlerBase<WriteAchievementCommand, AchievementProposalDto>
{
    protected override async Task<Result<AchievementProposalDto>> HandleAsync(WriteAchievementCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!AchievementFormats.All.Contains(input.Format) || !AchievementLanguages.All.Contains(input.Language))
            return Fail([CareerErrors.InvalidAchievement]);

        // Read in its own unit: the AI call below must not hold a transaction open.
        var context = await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var wanted = (input.LogEntryIds ?? []).ToHashSet();
            var entries = wanted.Count == 0 ? [] : (await ctx.AcquireRepository<ILogEntryRepository>()
                .ListForUserAsync(input.UserId, new LogEntryFilter(null, null, null, null), token)).Where(e => wanted.Contains(e.Id)).ToList();
            if (entries.Count != wanted.Count) return Result<AchievementContext>.Failure([CareerErrors.LogEntryNotFound]);

            var project = input.ProjectId is { } pid ? await ctx.AcquireRepository<IProjectRepository>().FindForUserAsync(pid, input.UserId, token) : null;
            if (input.ProjectId is not null && project is null) return Result<AchievementContext>.Failure([CareerErrors.ProjectNotFound]);

            var positionId = input.PositionId ?? project?.PositionId ?? entries.Select(e => e.PositionId).FirstOrDefault(p => p is not null);
            var position = positionId is { } id ? await ctx.AcquireRepository<IPositionRepository>().FindForUserAsync(id, input.UserId, token) : null;
            var company = position is null ? null : await ctx.AcquireRepository<ICompanyRepository>().FindForUserAsync(position.CompanyId, input.UserId, token);
            var notes = Text.Optional(input.Notes);
            if (entries.Count == 0 && project is null && notes is null) return Result<AchievementContext>.Failure([CareerErrors.AchievementNeedsSource]);
            return Result<AchievementContext>.Success(new AchievementContext(company?.Name, position?.Title, project, entries, notes?[..Math.Min(notes.Length, 4000)]));
        }, cancellationToken: ct);
        if (context.IsFailure) return Fail([.. context.Errors]);

        var answer = await textCompletion.CompleteAsync(input.UserId, AchievementWriting.Instruction(input.Format, input.Language),
            AchievementWriting.Context(context.Value!), ct);
        if (answer.IsFailure) return Fail([.. answer.Errors]);
        return AchievementWriting.Parse(answer.Value!, input.Format) is { } proposal ? Ok(proposal) : Fail([CareerErrors.AchievementWriteFailed]);
    }
}
