using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteItem;

public sealed class DeleteItemCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<DeleteItemCommand, bool>
{

    protected override async Task<Result<bool>> HandleAsync(DeleteItemCommand request, CancellationToken ct)
    {
        var input = request.Input;
        // The attachments go with the item (ON DELETE CASCADE); their files stay in the library.
        return await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Member, token);
            if (access.IsFailure) return Fail([.. access.Errors]);
            var (_, item) = access.Value;

            var items = ctx.AcquireRepository<IWorkItemRepository>();
            if (await items.HasChildrenAsync(item.Id, token)) return Fail(ItemErrors.HasChildren);

            await items.RemoveAsync(item, token);
            return Ok(true);
        }, cancellationToken: ct);
    }
}
