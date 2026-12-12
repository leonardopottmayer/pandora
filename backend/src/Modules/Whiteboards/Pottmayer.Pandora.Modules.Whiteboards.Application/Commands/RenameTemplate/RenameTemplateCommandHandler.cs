using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameTemplate;

public sealed class RenameTemplateCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<RenameTemplateCommand, UserTemplateDto>
{
    protected override async Task<Result<UserTemplateDto>> HandleAsync(RenameTemplateCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var templates = ctx.AcquireRepository<IUserTemplateRepository>();
            var template = await templates.FindForUserAsync(input.TemplateId, input.UserId, token);
            if (template is null) return Result<UserTemplate>.Failure([BoardErrors.TemplateNotFound]);
            if (template.Rename(input.Name, timeProvider) is { } error) return Result<UserTemplate>.Failure([error]);
            await templates.UpdateAsync(template, token);
            return Result<UserTemplate>.Success(template);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(UserTemplateDto.From(result.Value!));
    }
}
