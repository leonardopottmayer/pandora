using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Documents;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Career.Domain.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Pandora.Modules.Notes.Abstractions.Study;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.GenerateDocument;

public sealed class GenerateDocumentCommandHandler(
    IUnitOfWorkFactory factory, ITextCompletion textCompletion, INoteStudySource notes, IEffectiveTimeZoneResolver timeZones, TimeProvider timeProvider)
    : CommandHandlerBase<GenerateDocumentCommand, GeneratedDocumentDto>
{
    private const int MaxPages = 10;

    protected override async Task<Result<GeneratedDocumentDto>> HandleAsync(GenerateDocumentCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var target = Text.Optional(input.Target);
        var instructions = Text.Optional(input.Instructions);
        if (!DocumentKinds.All.Contains(input.Kind) || !AchievementLanguages.All.Contains(input.Language) || target?.Length > 8_000 || instructions?.Length > DocumentWriting.InstructionsMaxLength)
            return Fail([CareerErrors.InvalidDocument]);
        var today = await timeZones.ResolveTodayAsync(input.UserId, timeProvider.GetUtcNow(), ct);

        // Read in its own unit: the AI call below must not hold a transaction open. Salaries are never read.
        var read = await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            RuleSet? rules = null;
            if (input.RuleProfileId is { } profileId)
            {
                var profile = await ctx.AcquireRepository<IRuleProfileRepository>().FindForUserAsync(profileId, input.UserId, token);
                if (profile is null) return Result<(ResumeContext, RuleSet?)>.Failure([CareerErrors.RuleProfileNotFound]);
                rules = profile.ToRuleSet();
            }
            var technologies = await TechnologyUsage.DescribeAsync(ctx.AcquireRepository<IPositionRepository>(), ctx.AcquireRepository<IProjectRepository>(),
                ctx.AcquireRepository<ITechnologyLinkRepository>(), input.UserId,
                await ctx.AcquireRepository<ITechnologyRepository>().ListForUserAsync(input.UserId, token), today, token);
            var context = new ResumeContext(
                await ctx.AcquireRepository<IProfileRepository>().FindForUserAsync(input.UserId, token),
                await ctx.AcquireRepository<ICompanyRepository>().ListForUserAsync(input.UserId, token),
                await ctx.AcquireRepository<IPositionRepository>().ListForUserAsync(input.UserId, token),
                await ctx.AcquireRepository<IProjectRepository>().ListForUserAsync(input.UserId, token),
                await ctx.AcquireRepository<IAchievementRepository>().ListForUserAsync(input.UserId, token),
                technologies,
                await ctx.AcquireRepository<ICredentialRepository>().ListForUserAsync(input.UserId, token),
                []);
            return Result<(ResumeContext, RuleSet?)>.Success((context, rules));
        }, cancellationToken: ct);
        if (read.IsFailure) return Fail([.. read.Errors]);
        var (resume, rules) = read.Value;

        // Notes pages only when the user ticks "include linked pages"; a page that cannot be read is left out.
        if (input.IncludeNotesPages)
        {
            var pageIds = resume.Companies.Select(x => x.NotesPageId).Concat(resume.Positions.Select(x => x.NotesPageId))
                .Concat(resume.Projects.Select(x => x.NotesPageId)).OfType<Guid>().Distinct().Take(MaxPages);
            var pages = new List<(string, string)>();
            foreach (var pageId in pageIds)
                if (await notes.ReadPageTextAsync(input.UserId, pageId, ct) is { IsSuccess: true, Value: { } page })
                {
                    var body = string.Join('\n', page.Blocks.Select(b => b.Text));
                    pages.Add((page.Title, body[..Math.Min(body.Length, DocumentWriting.PageMaxLength)]));
                }
            resume = resume with { Pages = pages };
        }

        var names = resume.Technologies.ToDictionary(t => t.Id, t => t.Name);
        var highlight = (rules?.HighlightTechnologyIds ?? []).Select(id => names.GetValueOrDefault(id)).OfType<string>().ToList();
        var answer = await textCompletion.CompleteAsync(input.UserId,
            DocumentWriting.GenerateInstruction(input.Kind, input.Language, rules, highlight, target, instructions), DocumentWriting.Context(resume), ct);
        if (answer.IsFailure) return Fail([.. answer.Errors]);

        var known = resume.Achievements.Select(a => a.Id).Concat(resume.Positions.Select(p => p.Id)).Concat(resume.Credentials.Select(c => c.Id)).ToHashSet();
        if (DocumentWriting.Parse(answer.Value!, known) is not { } content) return Fail([CareerErrors.DocumentWriteFailed]);
        var warnings = rules is null ? [] : DocumentChecks.Check(content, rules, resume.Achievements.ToDictionary(a => a.Id, a => a.Format), names);
        return Ok(GeneratedDocumentDto.From(content, warnings));
    }
}
