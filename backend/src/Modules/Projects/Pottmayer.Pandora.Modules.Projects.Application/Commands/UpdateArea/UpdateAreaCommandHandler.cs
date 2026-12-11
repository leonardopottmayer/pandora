using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateArea;

public sealed class UpdateAreaCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<UpdateAreaCommand, AreaDto>
{
    protected override async Task<Result<AreaDto>> HandleAsync(UpdateAreaCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await AreaEditor.RequireAsync(ctx, input.Key, input.UserId, input.AreaId, token);
            if (loaded.IsFailure) return Result<AreaDto>.Failure([.. loaded.Errors]);
            var (_, all, area) = loaded.Value;
            if (ItemType.CleanName(input.Name) is { } name && TreeNodes.NameTaken(all, area.ParentId, name, area.Id))
                return Result<AreaDto>.Failure([AreaErrors.NameTaken]);
            if (area.Rename(input.Name) is { } error) return Result<AreaDto>.Failure([error]);

            await ctx.AcquireRepository<IAreaRepository>().UpdateAsync(area, token);
            return Result<AreaDto>.Success(AreaEditor.Node(all, area));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
