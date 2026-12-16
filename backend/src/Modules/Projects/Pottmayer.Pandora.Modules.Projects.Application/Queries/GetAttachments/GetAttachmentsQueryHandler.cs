using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetAttachments;

public sealed class GetAttachmentsQueryHandler(IUnitOfWorkFactory factory, ILibrary library) : QueryHandlerBase<GetAttachmentsQuery, IReadOnlyList<AttachmentDto>>
{

    protected override async Task<Result<IReadOnlyList<AttachmentDto>>> HandleAsync(GetAttachmentsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<IReadOnlyList<ItemAttachment>>.Failure([.. access.Errors]);
            return Result<IReadOnlyList<ItemAttachment>>.Success(
                await ctx.AcquireRepository<IItemAttachmentRepository>().ListForItemAsync(access.Value.Item.Id, token));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(await AttachmentDto.FromManyAsync(library, result.Value!, ct));
    }
}
