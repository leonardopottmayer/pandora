using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteTemplate;

public sealed class DeleteTemplateCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<DeleteTemplateCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteTemplateCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var templates = ctx.AcquireRepository<IUserTemplateRepository>();
            var template = await templates.FindForUserAsync(input.TemplateId, input.UserId, token);
            if (template is null) return Result<bool>.Failure([BoardErrors.TemplateNotFound]);
            await templates.RemoveAsync(template, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);
    }
}
