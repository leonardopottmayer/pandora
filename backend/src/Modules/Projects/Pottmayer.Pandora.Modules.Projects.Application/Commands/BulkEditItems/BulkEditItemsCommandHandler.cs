using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Localization.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.BulkEditItems;

public sealed class BulkEditItemsCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider, IMessageProvider messages)
    : CommandHandlerBase<BulkEditItemsCommand, BulkEditResultDto>
{
    public const int MaxItems = 500;

    private static readonly string[] Clearable = ["assignee", "iteration", "area", "release", "parent", "priority"];

    protected override async Task<Result<BulkEditResultDto>> HandleAsync(BulkEditItemsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var keys = input.ItemKeys.Select(k => k.Trim().ToUpperInvariant()).Distinct().ToList();
        var clear = (input.Clear ?? []).ToHashSet();
        if (keys.Count is 0 or > MaxItems || clear.Any(c => !Clearable.Contains(c))) return Fail(ItemErrors.InvalidBulk);

        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Member, token);
            if (access.IsFailure) return Result<BulkEditResultDto>.Failure([.. access.Errors]);
            var project = access.Value!;
            var repository = ctx.AcquireRepository<IWorkItemRepository>();

            var parsed = keys.Select(k => (Key: k, Parsed: ItemKey.TryParse(k))).ToList();
            var numbers = parsed.Where(p => p.Parsed?.ProjectKey == project.Key).Select(p => p.Parsed!.Number).ToList();
            var byNumber = (await repository.ListByNumbersAsync(project.Id, numbers, token)).ToDictionary(i => i.Number);
            if (parsed.FirstOrDefault(p => p.Parsed?.ProjectKey != project.Key || !byNumber.ContainsKey(p.Parsed.Number)) is { Key: { } missing })
                return Failed(missing, ItemErrors.NotFound);
            var items = parsed.Select(p => byNumber[p.Parsed!.Number]).ToList();

            Guid? parentId = null;
            if (input.Changes.ParentKey is { } parentKey)
            {
                var parentNumber = ItemKey.TryParse(parentKey) is { } pk && pk.ProjectKey == project.Key ? pk.Number : 0;
                if (await repository.FindByNumberAsync(project.Id, parentNumber, token) is not { } parent)
                    return Result<BulkEditResultDto>.Failure([ItemErrors.InvalidParent]);
                parentId = parent.Id;
            }

            // Every item is checked before any changes: the unit of work saves tracked changes even when this fails.
            var scope = await ItemEditScope.LoadAsync(ctx, project, token);
            var checkedEdits = new List<CheckedEdit>();
            foreach (var item in items)
            {
                var checkedEdit = await ItemEditor.CheckAsync(ctx, scope, item, EditFor(item, input.Changes, clear, parentId), token);
                if (checkedEdit.IsFailure) return Failed($"{project.Key}-{item.Number}", checkedEdit.Errors[0]);
                checkedEdits.Add(checkedEdit.Value!);
            }

            var parentNumbers = await repository.NumbersAsync(
                items.Select(i => i.ParentId).Append(parentId).OfType<Guid>(), token);
            string? KeyOf(Guid? id) => id is { } x && parentNumbers.TryGetValue(x, out var n) ? $"{project.Key}-{n}" : null;

            var updated = 0;
            foreach (var checkedEdit in checkedEdits)
            {
                var changes = ItemEditor.Apply(scope, checkedEdit, KeyOf, timeProvider);
                if (changes.Count == 0) continue;
                await ItemEditor.SaveAsync(ctx, checkedEdit.Item, changes, input.UserId, timeProvider, token);
                updated++;
            }
            return Result<BulkEditResultDto>.Success(new BulkEditResultDto(updated));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }

    /// <summary>The item's current values with the bulk changes applied, then the cleared fields emptied.</summary>
    private static ItemEdit EditFor(WorkItem item, BulkChanges changes, IReadOnlySet<string> clear, Guid? parentId)
    {
        var removed = changes.RemoveTags ?? [];
        IReadOnlyList<string> tags =
            [.. item.Tags.Where(t => !removed.Contains(t, StringComparer.OrdinalIgnoreCase)), .. changes.AddTags ?? []];
        var fields = new WorkItemFields(
            item.Title, item.Description, item.AcceptanceCriteria,
            clear.Contains("priority") ? null : changes.Priority ?? item.Priority,
            clear.Contains("assignee") ? null : changes.AssigneeId ?? item.AssigneeId,
            item.StoryPoints, item.OriginalWork, item.RemainingWork, item.CompletedWork, item.StartDate, item.DueDate, item.TargetDate, tags);
        return new ItemEdit(
            item.ItemTypeId,
            clear.Contains("parent") ? null : parentId ?? item.ParentId,
            changes.StateId ?? item.StateId,
            fields, changes.Reason, changes.Custom,
            clear.Contains("iteration") ? null : changes.IterationId ?? item.IterationId,
            clear.Contains("area") ? null : changes.AreaId ?? item.AreaId,
            clear.Contains("release") ? null : changes.ReleaseId ?? item.ReleaseId);
    }

    private Result<BulkEditResultDto> Failed(string itemKey, Error inner) =>
        Result<BulkEditResultDto>.Failure([ItemErrors.BulkFailed(itemKey, messages.Get(inner.Code, inner.Message))]);
}
