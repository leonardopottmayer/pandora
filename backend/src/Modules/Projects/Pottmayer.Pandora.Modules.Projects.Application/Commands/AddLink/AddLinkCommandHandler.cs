using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.AddLink;

public sealed class AddLinkCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<AddLinkCommand, IReadOnlyList<ItemLinkDto>>
{
    protected override async Task<Result<IReadOnlyList<ItemLinkDto>>> HandleAsync(AddLinkCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (ItemLink.Parse(input.Kind) is not { } parsed) return Fail(LinkErrors.InvalidKind);
        var (kind, outgoing) = parsed;

        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Member, token);
            if (access.IsFailure) return Result<IReadOnlyList<ItemLinkDto>>.Failure([.. access.Errors]);
            var (project, item) = access.Value;
            var target = await LinkEditor.RequireTargetAsync(ctx, project, item, input.TargetKey, token);
            if (target.IsFailure) return Result<IReadOnlyList<ItemLinkDto>>.Failure([.. target.Errors]);
            var other = target.Value!;

            var (fromId, toId) = outgoing ? (item.Id, other.Id) : (other.Id, item.Id);
            var repository = ctx.AcquireRepository<IWorkItemRepository>();
            var links = await repository.ListLinksAsync(item.Id, token);
            if (links.Any(l => l.Joins(fromId, toId, kind))) return Result<IReadOnlyList<ItemLinkDto>>.Failure([LinkErrors.Exists]);

            var created = ItemLink.Create(fromId, toId, kind, input.UserId, timeProvider);
            if (created.IsFailure) return Result<IReadOnlyList<ItemLinkDto>>.Failure([.. created.Errors]);
            var link = created.Value!;
            await repository.AddLinkAsync(link, token);
            await LinkEditor.AddHistoryAsync(ctx, item, input.UserId, null, LinkEditor.Describe(link, item, project.Key, other.Number), timeProvider, token);

            return Result<IReadOnlyList<ItemLinkDto>>.Success(await LinkEditor.ToDtosAsync(ctx, project, item, [.. links, link], token));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
