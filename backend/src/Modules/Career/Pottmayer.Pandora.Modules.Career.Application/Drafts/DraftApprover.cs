using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Career.Application.Drafts;

/// <summary>
/// Turns drafts into real rows inside one unit of work (spec §7.1): approving creates the row (its parent draft
/// first), merging fills only the empty fields of an existing one. Technologies are matched by name or alias and
/// created when new; one approver remembers the ones it created, so "approve all" never creates a name twice.
/// </summary>
public sealed class DraftApprover(IDataContext ctx, Guid userId, TimeProvider time)
{
    private Dictionary<string, Guid>? _technologies;

    private IDraftRepository Drafts => ctx.AcquireRepository<IDraftRepository>();

    public async Task<Result<Guid>> ApproveAsync(Draft draft, CancellationToken ct)
    {
        if (!draft.IsPending) return Result<Guid>.Failure([CareerErrors.DraftNotPending]);
        var created = draft.Kind switch
        {
            DraftKinds.Company => await CreateCompanyAsync(draft, ct),
            DraftKinds.Position => await CreatePositionAsync(draft, ct),
            DraftKinds.Project => await CreateProjectAsync(draft, ct),
            DraftKinds.Credential => await CreateCredentialAsync(draft, ct),
            _ => await CreateLogEntryAsync(draft, ct),
        };
        if (created.IsFailure) return created;

        draft.Approve(created.Value, time);
        await Drafts.UpdateAsync(draft, ct);
        return created;
    }

    /// <summary>Fills the empty fields of <paramref name="targetId"/>, a record of the draft's kind, and adds its technologies.</summary>
    public async Task<Result<Guid>> MergeAsync(Draft draft, Guid targetId, CancellationToken ct)
    {
        if (!draft.IsPending) return Result<Guid>.Failure([CareerErrors.DraftNotPending]);
        var merged = draft.Kind switch
        {
            DraftKinds.Company => await MergeCompanyAsync(draft, targetId, ct),
            DraftKinds.Position => await MergePositionAsync(draft, targetId, ct),
            DraftKinds.Project => await MergeProjectAsync(draft, targetId, ct),
            DraftKinds.Credential => await MergeCredentialAsync(draft, targetId, ct),
            _ => Result.Failure([CareerErrors.DraftCannotMerge]),
        };
        if (merged.IsFailure) return Result<Guid>.Failure(merged.Errors);

        draft.Merge(targetId, time);
        await Drafts.UpdateAsync(draft, ct);
        return Result<Guid>.Success(targetId);
    }

    private async Task<Result<Guid>> CreateCompanyAsync(Draft draft, CancellationToken ct)
    {
        if (DraftPayloads.Read<CompanyDraft>(draft.Payload) is not { } d) return Invalid();
        var company = Company.Create(userId, new CompanyFields(d.Name ?? "", d.Website, d.Location, null), time);
        if (company.IsFailure) return Result<Guid>.Failure(company.Errors);
        await ctx.AcquireRepository<ICompanyRepository>().AddAsync(company.Value!, ct);
        return Result<Guid>.Success(company.Value!.Id);
    }

    private async Task<Result<Guid>> CreatePositionAsync(Draft draft, CancellationToken ct)
    {
        if (DraftPayloads.Read<PositionDraft>(draft.Payload) is not { } d) return Invalid();
        if (d.StartDate is not { } start) return Result<Guid>.Failure([CareerErrors.InvalidPosition]);

        Guid companyId;
        if (d.CompanyId is { } chosen)
        {
            if (await ctx.AcquireRepository<ICompanyRepository>().FindForUserAsync(chosen, userId, ct) is null)
                return Result<Guid>.Failure([CareerErrors.CompanyNotFound]);
            companyId = chosen;
        }
        else
        {
            var parent = await ParentAsync(draft, DraftKinds.Company, d.CompanyRef, ct);
            if (parent.IsFailure) return parent;
            companyId = parent.Value;
        }

        var position = Position.Create(userId, new PositionFields(
            companyId, d.Title ?? "", d.EmploymentType ?? "other", d.WorkMode, start, d.EndDate, d.Summary, null), time);
        if (position.IsFailure) return Result<Guid>.Failure(position.Errors);
        await ctx.AcquireRepository<IPositionRepository>().AddAsync(position.Value!, ct);
        await LinkAsync(new TechnologyOwner(TechnologyOwnerKind.Position, position.Value!.Id), d.Technologies, [], ct);
        return Result<Guid>.Success(position.Value!.Id);
    }

    private async Task<Result<Guid>> CreateProjectAsync(Draft draft, CancellationToken ct)
    {
        if (DraftPayloads.Read<ProjectDraft>(draft.Payload) is not { } d) return Invalid();

        Guid? positionId = null;
        if (d.PositionId is { } chosen)
        {
            if (await ctx.AcquireRepository<IPositionRepository>().FindForUserAsync(chosen, userId, ct) is null)
                return Result<Guid>.Failure([CareerErrors.PositionNotFound]);
            positionId = chosen;
        }
        else if (d.PositionRef is not null)
        {
            var parent = await ParentAsync(draft, DraftKinds.Position, d.PositionRef, ct);
            if (parent.IsFailure) return parent;
            positionId = parent.Value;
        }

        var project = Project.Create(userId, new ProjectFields(
            positionId, d.Name ?? "", d.Context, d.Role, d.Summary, d.Impact, d.StartDate, d.EndDate, d.Url,
            d.RepositoryUrl, null), time);
        if (project.IsFailure) return Result<Guid>.Failure(project.Errors);
        await ctx.AcquireRepository<IProjectRepository>().AddAsync(project.Value!, ct);
        await LinkAsync(new TechnologyOwner(TechnologyOwnerKind.Project, project.Value!.Id), d.Technologies, [], ct);
        return Result<Guid>.Success(project.Value!.Id);
    }

    private async Task<Result<Guid>> CreateCredentialAsync(Draft draft, CancellationToken ct)
    {
        if (DraftPayloads.Read<CredentialDraft>(draft.Payload) is not { } d) return Invalid();
        var credential = Credential.Create(userId, new CredentialFields(
            d.Kind ?? "", d.Title ?? "", d.Institution, d.Level, d.StartDate, d.EndDate, d.Url, d.Details), time);
        if (credential.IsFailure) return Result<Guid>.Failure(credential.Errors);
        await ctx.AcquireRepository<ICredentialRepository>().AddAsync(credential.Value!, ct);
        return Result<Guid>.Success(credential.Value!.Id);
    }

    private async Task<Result<Guid>> CreateLogEntryAsync(Draft draft, CancellationToken ct)
    {
        if (DraftPayloads.Read<LogEntryDraft>(draft.Payload) is not { OccurredOn: { } occurredOn } d) return Invalid();

        Guid? positionId = null;
        if (d.ProjectId is { } projectId)
        {
            var project = await ctx.AcquireRepository<IProjectRepository>().FindForUserAsync(projectId, userId, ct);
            if (project is null) return Result<Guid>.Failure([CareerErrors.ProjectNotFound]);
            positionId = project.PositionId;
        }

        var entry = LogEntry.Create(userId, new LogEntryFields(occurredOn, d.Kind ?? "note", d.Text ?? "", positionId, d.ProjectId), time);
        if (entry.IsFailure) return Result<Guid>.Failure(entry.Errors);
        await ctx.AcquireRepository<ILogEntryRepository>().AddAsync(entry.Value!, ct);
        await LinkAsync(new TechnologyOwner(TechnologyOwnerKind.LogEntry, entry.Value!.Id), d.Technologies, [], ct);
        return Result<Guid>.Success(entry.Value!.Id);
    }

    private async Task<Result> MergeCompanyAsync(Draft draft, Guid targetId, CancellationToken ct)
    {
        var repo = ctx.AcquireRepository<ICompanyRepository>();
        if (await repo.FindForUserAsync(targetId, userId, ct) is not { } c) return Result.Failure([CareerErrors.MergeTargetNotFound]);
        if (DraftPayloads.Read<CompanyDraft>(draft.Payload) is not { } d) return Result.Failure([CareerErrors.InvalidDraft]);
        var updated = c.Update(new CompanyFields(c.Name, c.Website ?? d.Website, c.Location ?? d.Location, c.NotesPageId), time);
        if (updated.IsSuccess) await repo.UpdateAsync(c, ct);
        return updated;
    }

    private async Task<Result> MergePositionAsync(Draft draft, Guid targetId, CancellationToken ct)
    {
        var repo = ctx.AcquireRepository<IPositionRepository>();
        if (await repo.FindForUserAsync(targetId, userId, ct) is not { } p) return Result.Failure([CareerErrors.MergeTargetNotFound]);
        if (DraftPayloads.Read<PositionDraft>(draft.Payload) is not { } d) return Result.Failure([CareerErrors.InvalidDraft]);
        var updated = p.Update(new PositionFields(
            p.CompanyId, p.Title, p.EmploymentType, p.WorkMode ?? d.WorkMode, p.StartDate, p.EndDate, p.Summary ?? d.Summary,
            p.NotesPageId), time);
        if (updated.IsFailure) return updated;
        await repo.UpdateAsync(p, ct);
        await LinkAsync(new TechnologyOwner(TechnologyOwnerKind.Position, p.Id), d.Technologies, await CurrentAsync(p.Id, ct), ct);
        return updated;
    }

    private async Task<Result> MergeProjectAsync(Draft draft, Guid targetId, CancellationToken ct)
    {
        var repo = ctx.AcquireRepository<IProjectRepository>();
        if (await repo.FindForUserAsync(targetId, userId, ct) is not { } p) return Result.Failure([CareerErrors.MergeTargetNotFound]);
        if (DraftPayloads.Read<ProjectDraft>(draft.Payload) is not { } d) return Result.Failure([CareerErrors.InvalidDraft]);
        var updated = p.Update(new ProjectFields(
            p.PositionId, p.Name, p.Context ?? d.Context, p.Role ?? d.Role, p.Summary ?? d.Summary, p.Impact ?? d.Impact,
            p.StartDate ?? d.StartDate, p.EndDate ?? d.EndDate, p.Url ?? d.Url, p.RepositoryUrl ?? d.RepositoryUrl,
            p.NotesPageId), time);
        if (updated.IsFailure) return updated;
        await repo.UpdateAsync(p, ct);
        await LinkAsync(new TechnologyOwner(TechnologyOwnerKind.Project, p.Id), d.Technologies, await CurrentAsync(p.Id, ct), ct);
        return updated;
    }

    private async Task<Result> MergeCredentialAsync(Draft draft, Guid targetId, CancellationToken ct)
    {
        var repo = ctx.AcquireRepository<ICredentialRepository>();
        if (await repo.FindForUserAsync(targetId, userId, ct) is not { } c) return Result.Failure([CareerErrors.MergeTargetNotFound]);
        if (DraftPayloads.Read<CredentialDraft>(draft.Payload) is not { } d) return Result.Failure([CareerErrors.InvalidDraft]);
        var updated = c.Update(new CredentialFields(
            c.Kind, c.Title, c.Institution ?? d.Institution, c.Level ?? d.Level, c.StartDate ?? d.StartDate,
            c.EndDate ?? d.EndDate, c.Url ?? d.Url, c.Details ?? d.Details), time);
        if (updated.IsSuccess) await repo.UpdateAsync(c, ct);
        return updated;
    }

    /// <summary>The row a parent draft of the same import became, approving it first when it is still pending.</summary>
    private async Task<Result<Guid>> ParentAsync(Draft child, string kind, string? parentRef, CancellationToken ct)
    {
        var parent = parentRef is null || child.ImportId is null
            ? null
            : (await Drafts.ListForUserAsync(userId, child.ImportId, ct)).FirstOrDefault(d => d.Kind == kind && d.Ref == parentRef);
        if (parent is null) return Result<Guid>.Failure([CareerErrors.DraftParentMissing]);
        if (parent.IsPending) return await ApproveAsync(parent, ct);
        return parent.ResultId is { } id ? Result<Guid>.Success(id) : Result<Guid>.Failure([CareerErrors.DraftParentMissing]);
    }

    private async Task<IReadOnlyCollection<Guid>> CurrentAsync(Guid ownerId, CancellationToken ct) =>
        [.. (await ctx.AcquireRepository<ITechnologyLinkRepository>().ListForOwnersAsync([ownerId], ct)).Select(l => l.TechnologyId)];

    /// <summary>Links the named technologies the owner does not have yet, creating the ones the user does not have.</summary>
    private async Task LinkAsync(TechnologyOwner owner, IReadOnlyList<string>? names, IReadOnlyCollection<Guid> current, CancellationToken ct)
    {
        if (names is null or { Count: 0 }) return;
        var technologies = ctx.AcquireRepository<ITechnologyRepository>();
        _technologies ??= (await technologies.ListForUserAsync(userId, ct))
            .GroupBy(t => DraftMatching.TechnologyKey(t.Name)).ToDictionary(g => g.Key, g => g.First().Id);

        var links = ctx.AcquireRepository<ITechnologyLinkRepository>();
        var linked = current.ToHashSet();
        foreach (var name in names)
        {
            var key = DraftMatching.TechnologyKey(name);
            if (key.Length == 0) continue;
            if (!_technologies.TryGetValue(key, out var id))
            {
                var created = Technology.Create(userId, name, "other", time);
                if (created.IsFailure) continue;
                await technologies.AddAsync(created.Value!, ct);
                _technologies[key] = id = created.Value!.Id;
            }
            if (linked.Add(id)) await links.AddAsync(TechnologyLink.Create(id, owner, time), ct);
        }
    }

    private static Result<Guid> Invalid() => Result<Guid>.Failure([CareerErrors.InvalidDraft]);
}
