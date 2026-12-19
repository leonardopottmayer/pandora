using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeletePosition;

public sealed class DeletePositionCommandHandler(IUnitOfWorkFactory factory)
    : CommandHandlerBase<DeletePositionCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeletePositionCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var positions = ctx.AcquireRepository<IPositionRepository>();
            var position = await positions.FindForUserAsync(input.PositionId, input.UserId, token);
            if (position is null) return Fail([CareerErrors.PositionNotFound]);
            if (await ctx.AcquireRepository<IProjectRepository>().AnyForPositionAsync(position.Id, token))
                return Fail([CareerErrors.PositionHasProjects]);
            // Salaries and technology links go with it through ON DELETE CASCADE.
            await positions.RemoveAsync(position, token);
            return Ok(true);
        }, cancellationToken: ct);
    }
}
