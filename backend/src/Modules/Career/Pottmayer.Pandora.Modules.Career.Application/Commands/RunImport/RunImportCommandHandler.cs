using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Drafts;
using Pottmayer.Pandora.Modules.Career.Application.Imports;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Pandora.Modules.Channels.Abstractions;
using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.RunImport;

/// <summary>
/// Reads one import (spec §7.2) and reports it in the bell: started, drafting, then done with the draft count or
/// failed. AI runs outside any transaction; the drafts and the import's new status are saved together.
/// </summary>
public sealed class RunImportCommandHandler(
    IUnitOfWorkFactory factory,
    ILibrary library,
    IFileReading fileReading,
    ITextCompletion textCompletion,
    IProcessNotifier notifier,
    TimeProvider timeProvider)
    : CommandHandlerBase<RunImportCommand, bool>
{
    public const string Category = "career.import";

    /// <summary>How long an import may stay reading before it counts as cut by a restart.</summary>
    public static readonly TimeSpan StuckAfter = TimeSpan.FromMinutes(10);

    private static readonly IReadOnlyDictionary<string, string> NoPayload = new Dictionary<string, string>();

    public static string ProcessKey(Guid importId) => $"career.import:{importId}";

    public static string Link(Guid importId) => $"/carreira/caixa?import={importId}";

    protected override async Task<Result<bool>> HandleAsync(RunImportCommand request, CancellationToken ct)
    {
        await FailStuckAsync(ct);

        var import = await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var imports = ctx.AcquireRepository<IImportRepository>();
            var next = await imports.NextQueuedAsync(token);
            if (next is null) return null;
            next.MarkReading(timeProvider);
            await imports.UpdateAsync(next, token);
            return next;
        }, cancellationToken: ct);
        if (import is null) return Ok(false);

        await notifier.StartAsync(import.UserId, Category, ProcessKey(import.Id), "career.import.reading", NoPayload,
            Link(import.Id), steps: 2, ct: ct);

        Result<IReadOnlyList<ImportItem>> read;
        try
        {
            read = await ReadAsync(import, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            read = Result<IReadOnlyList<ImportItem>>.Failure([Error.Business("Career.ImportReadFailed", ex.Message)]);
        }
        if (read.IsFailure)
        {
            await FailAsync(import.Id, import.UserId, string.Join("; ", read.Errors.Select(e => e.Message)), ct);
            return Ok(true);
        }

        await notifier.StepAsync(import.UserId, ProcessKey(import.Id), "career.import.drafting", NoPayload, step: 2, ct: ct);
        var count = await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var stored = await ctx.AcquireRepository<IImportRepository>().FindForUserAsync(import.Id, import.UserId, token);
            if (stored is null) return 0;
            var drafts = await DraftsAsync(ctx.AcquireRepository<ICompanyRepository>(), ctx.AcquireRepository<IPositionRepository>(),
                ctx.AcquireRepository<IProjectRepository>(), ctx.AcquireRepository<ICredentialRepository>(), stored, read.Value!, token);
            foreach (var draft in drafts)
                await ctx.AcquireRepository<IDraftRepository>().AddAsync(draft, token);
            stored.MarkRead(timeProvider);
            await ctx.AcquireRepository<IImportRepository>().UpdateAsync(stored, token);
            return drafts.Count;
        }, cancellationToken: ct);

        await notifier.FinishAsync(import.UserId, ProcessKey(import.Id), true, "career.import.done",
            new Dictionary<string, string> { ["count"] = count.ToString(System.Globalization.CultureInfo.InvariantCulture) },
            Link(import.Id), ct);
        return Ok(true);
    }

    private async Task<Result<IReadOnlyList<ImportItem>>> ReadAsync(Import import, CancellationToken ct)
    {
        Result<string> answer;
        if (import.Text is { } text)
        {
            answer = await textCompletion.CompleteAsync(import.UserId, ImportReading.Instruction, text, ct);
        }
        else
        {
            var file = await library.OpenAsync(import.UserId, import.LibraryFileId!.Value, ct: ct);
            if (file is null)
                return Result<IReadOnlyList<ImportItem>>.Failure([Error.NotFound("Career.ImportFileNotFound", "The file is no longer in the library.")]);
            answer = await fileReading.ReadAsync(import.UserId, ImportReading.Instruction, file.ContentType, file.Content, ct);
        }
        if (answer.IsFailure) return Result<IReadOnlyList<ImportItem>>.Failure(answer.Errors);

        return ImportReading.Parse(answer.Value!) is { } items
            ? Result<IReadOnlyList<ImportItem>>.Success(items)
            : Result<IReadOnlyList<ImportItem>>.Failure([Error.Business("Career.ImportUnreadable", "The AI answer was not the expected JSON.")]);
    }

    /// <summary>The import's drafts, parents first, each with the existing record it looks like (spec §7.1).</summary>
    private async Task<IReadOnlyList<Draft>> DraftsAsync(
        ICompanyRepository companyRepo, IPositionRepository positionRepo, IProjectRepository projectRepo,
        ICredentialRepository credentialRepo, Import import, IReadOnlyList<ImportItem> items, CancellationToken ct)
    {
        var userId = import.UserId;
        var companies = await companyRepo.ListForUserAsync(userId, ct);
        var positions = await positionRepo.ListForUserAsync(userId, ct);
        var projects = await projectRepo.ListForUserAsync(userId, ct);
        var credentials = await credentialRepo.ListForUserAsync(userId, ct);
        var matched = new Dictionary<(string Kind, string Ref), Guid?>();

        Guid? Parent(string kind, string? parentRef) =>
            parentRef is not null ? matched.GetValueOrDefault((kind, parentRef)) : null;

        var drafts = new List<Draft>();
        foreach (var item in items.OrderBy(i => DraftKinds.Order(i.Kind)))
        {
            Guid? match = null;
            switch (item.Kind)
            {
                case DraftKinds.Company when DraftPayloads.Read<CompanyDraft>(item.Payload) is { } c:
                    match = companies.FirstOrDefault(x => DraftMatching.CompanyKey(x.Name) == DraftMatching.CompanyKey(c.Name))?.Id;
                    break;
                case DraftKinds.Position when DraftPayloads.Read<PositionDraft>(item.Payload) is { StartDate: { } start } p
                    && Parent(DraftKinds.Company, p.CompanyRef) is { } companyId:
                    match = positions.FirstOrDefault(x => x.CompanyId == companyId
                        && DraftMatching.Overlaps(x.StartDate, x.EndDate, start, p.EndDate))?.Id;
                    break;
                case DraftKinds.Project when DraftPayloads.Read<ProjectDraft>(item.Payload) is { } j:
                    var positionId = Parent(DraftKinds.Position, j.PositionRef);
                    if (j.PositionRef is null || positionId is not null)
                        match = projects.FirstOrDefault(x => x.PositionId == positionId
                            && DraftMatching.Normalize(x.Name) == DraftMatching.Normalize(j.Name))?.Id;
                    break;
                case DraftKinds.Credential when DraftPayloads.Read<CredentialDraft>(item.Payload) is { } r:
                    match = credentials.FirstOrDefault(x => DraftMatching.Normalize(x.Title) == DraftMatching.Normalize(r.Title)
                        && DraftMatching.Normalize(x.Institution) == DraftMatching.Normalize(r.Institution))?.Id;
                    break;
            }
            if (item.Ref is not null) matched[(item.Kind, item.Ref)] = match;
            drafts.Add(Draft.FromImport(userId, import.Id, item.Kind, item.Ref, item.Payload, match, timeProvider));
        }
        return drafts;
    }

    private async Task FailAsync(Guid importId, Guid userId, string error, CancellationToken ct)
    {
        var failed = await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var imports = ctx.AcquireRepository<IImportRepository>();
            var import = await imports.FindForUserAsync(importId, userId, token);
            if (import is null) return null;
            import.MarkFailed(error, timeProvider);
            await imports.UpdateAsync(import, token);
            return import;
        }, cancellationToken: ct);
        if (failed is not null)
            await notifier.FinishAsync(failed.UserId, ProcessKey(failed.Id), false, "career.import.failed", NoPayload, Link(failed.Id), ct);
    }

    private async Task FailStuckAsync(CancellationToken ct)
    {
        var stuck = await factory.ExecuteAsync(CareerModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IImportRepository>().ListStuckAsync(timeProvider.GetUtcNow() - StuckAfter, token),
            cancellationToken: ct);
        foreach (var import in stuck)
            await FailAsync(import.Id, import.UserId, "The import was interrupted before it finished. Send it again.", ct);
    }
}
