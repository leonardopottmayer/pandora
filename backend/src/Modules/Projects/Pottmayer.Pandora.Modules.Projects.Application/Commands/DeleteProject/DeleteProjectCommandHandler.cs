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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteProject;

public sealed class DeleteProjectCommandHandler(IUnitOfWorkFactory factory, [FromKeyedServices(ProjectsModule.DatabaseKey)] IFileStorage fileStorage) : CommandHandlerBase<DeleteProjectCommand, bool>
{

    protected override async Task<Result<bool>> HandleAsync(DeleteProjectCommand request, CancellationToken ct)
    {
        var input = request.Input;
        // Everything in the project's tables goes through the foreign keys' ON DELETE CASCADE; the bytes of its
        // attachments live in the blob table and are removed after the commit.
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Admin, token);
            if (access.IsFailure) return Result<IReadOnlyList<string>>.Failure([.. access.Errors]);
            var keys = await ctx.AcquireRepository<IItemAttachmentRepository>().StorageKeysOfProjectAsync(access.Value!.Id, token);
            await ctx.AcquireRepository<IProjectRepository>().RemoveAsync(access.Value!, token);
            return Result<IReadOnlyList<string>>.Success(keys);
        }, cancellationToken: ct);

        if (result.IsFailure) return Fail([.. result.Errors]);
        foreach (var key in result.Value!) await fileStorage.DeleteAsync(key, ct);
        return Ok(true);
    }
}
