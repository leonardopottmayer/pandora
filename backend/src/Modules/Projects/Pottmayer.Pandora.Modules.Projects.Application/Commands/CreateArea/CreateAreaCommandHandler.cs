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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateArea;

public sealed class CreateAreaCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<CreateAreaCommand, AreaDto>
{
    protected override async Task<Result<AreaDto>> HandleAsync(CreateAreaCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await AreaEditor.LoadAsync(ctx, input.Key, input.UserId, ProjectRole.Admin, token);
            if (loaded.IsFailure) return Result<AreaDto>.Failure([.. loaded.Errors]);
            var (project, all) = loaded.Value;
            if (input.ParentId is { } parentId && all.All(a => a.Id != parentId))
                return Result<AreaDto>.Failure([AreaErrors.InvalidParent]);

            var created = Area.Create(project.Id, input.ParentId, input.Name, TreeNodes.ChildrenOf(all, input.ParentId).Count);
            if (created.IsFailure) return Result<AreaDto>.Failure([.. created.Errors]);
            var area = created.Value!;
            if (TreeNodes.NameTaken(all, input.ParentId, area.Name, null)) return Result<AreaDto>.Failure([AreaErrors.NameTaken]);

            await ctx.AcquireRepository<IAreaRepository>().AddAsync(area, token);
            return Result<AreaDto>.Success(AreaEditor.Node([.. all, area], area));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
