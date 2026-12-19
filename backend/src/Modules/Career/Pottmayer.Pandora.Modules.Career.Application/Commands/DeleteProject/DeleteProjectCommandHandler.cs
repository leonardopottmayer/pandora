using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteProject;

public sealed class DeleteProjectCommandHandler(IUnitOfWorkFactory factory)
    : CommandHandlerBase<DeleteProjectCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteProjectCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var projects = ctx.AcquireRepository<IProjectRepository>();
            var project = await projects.FindForUserAsync(input.ProjectId, input.UserId, token);
            if (project is null) return Fail([CareerErrors.ProjectNotFound]);
            // Technology links go with it, log entries lose it (ON DELETE CASCADE / SET NULL).
            await projects.RemoveAsync(project, token);
            return Ok(true);
        }, cancellationToken: ct);
    }
}
