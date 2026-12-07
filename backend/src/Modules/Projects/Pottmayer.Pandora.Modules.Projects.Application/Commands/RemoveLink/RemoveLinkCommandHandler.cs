using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.RemoveLink;

public sealed class RemoveLinkCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<RemoveLinkCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(RemoveLinkCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (ItemLink.Parse(input.Kind) is not { } parsed) return Fail(LinkErrors.InvalidKind);
        var (kind, outgoing) = parsed;

        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Member, token);
            if (access.IsFailure) return Result<bool>.Failure([.. access.Errors]);
            var (project, item) = access.Value;
            var target = await LinkEditor.RequireTargetAsync(ctx, project, item, input.TargetKey, token);
            if (target.IsFailure) return Result<bool>.Failure([.. target.Errors]);
            var other = target.Value!;

            // The kind as listed (outgoing) is enough: a stored kind also finds the link coming from the other item.
            var repository = ctx.AcquireRepository<IWorkItemRepository>();
            var links = await repository.ListLinksAsync(item.Id, token);
            var (fromId, toId) = outgoing ? (item.Id, other.Id) : (other.Id, item.Id);
            var link = links.FirstOrDefault(l => l.Joins(fromId, toId, kind)) ?? links.FirstOrDefault(l => l.Joins(toId, fromId, kind));
            if (link is null) return Result<bool>.Failure([LinkErrors.NotFound]);

            repository.RemoveLink(link);
            await LinkEditor.AddHistoryAsync(ctx, item, input.UserId, LinkEditor.Describe(link, item, project.Key, other.Number), null, timeProvider, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
