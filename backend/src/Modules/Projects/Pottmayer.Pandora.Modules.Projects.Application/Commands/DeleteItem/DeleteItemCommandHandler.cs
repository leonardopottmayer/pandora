using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteItem;

public sealed class DeleteItemCommandHandler(IUnitOfWorkFactory factory, [FromKeyedServices(ProjectsModule.DatabaseKey)] IFileStorage fileStorage) : CommandHandlerBase<DeleteItemCommand, bool>
{

    protected override async Task<Result<bool>> HandleAsync(DeleteItemCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Member, token);
            if (access.IsFailure) return Result<IReadOnlyList<string>>.Failure([.. access.Errors]);
            var (_, item) = access.Value;

            var items = ctx.AcquireRepository<IWorkItemRepository>();
            if (await items.HasChildrenAsync(item.Id, token)) return Result<IReadOnlyList<string>>.Failure([ItemErrors.HasChildren]);

            var attachments = await ctx.AcquireRepository<IItemAttachmentRepository>().ListForItemAsync(item.Id, token);
            await items.RemoveAsync(item, token);
            return Result<IReadOnlyList<string>>.Success([.. attachments.Select(a => a.StorageKey)]);
        }, cancellationToken: ct);

        if (result.IsFailure) return Fail([.. result.Errors]);
        foreach (var key in result.Value!) await fileStorage.DeleteAsync(key, ct);
        return Ok(true);
    }
}
