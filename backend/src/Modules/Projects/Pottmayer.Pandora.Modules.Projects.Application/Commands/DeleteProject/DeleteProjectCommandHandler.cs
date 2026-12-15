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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteProject;

public sealed class DeleteProjectCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<DeleteProjectCommand, bool>
{

    protected override async Task<Result<bool>> HandleAsync(DeleteProjectCommand request, CancellationToken ct)
    {
        var input = request.Input;
        // Everything in the project's tables goes through the foreign keys' ON DELETE CASCADE; the files of its
        // attachments stay in their uploaders' libraries.
        return await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Admin, token);
            if (access.IsFailure) return Fail([.. access.Errors]);
            await ctx.AcquireRepository<IProjectRepository>().RemoveAsync(access.Value!, token);
            return Ok(true);
        }, cancellationToken: ct);
    }
}
