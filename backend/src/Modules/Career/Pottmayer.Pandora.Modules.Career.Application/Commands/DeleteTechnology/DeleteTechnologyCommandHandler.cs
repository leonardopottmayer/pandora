using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteTechnology;

public sealed class DeleteTechnologyCommandHandler(IUnitOfWorkFactory factory)
    : CommandHandlerBase<DeleteTechnologyCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteTechnologyCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var technologies = ctx.AcquireRepository<ITechnologyRepository>();
            var technology = await technologies.FindForUserAsync(input.TechnologyId, input.UserId, token);
            if (technology is null) return Fail([CareerErrors.TechnologyNotFound]);
            // Its links go with it through ON DELETE CASCADE.
            await technologies.RemoveAsync(technology, token);
            return Ok(true);
        }, cancellationToken: ct);
    }
}
