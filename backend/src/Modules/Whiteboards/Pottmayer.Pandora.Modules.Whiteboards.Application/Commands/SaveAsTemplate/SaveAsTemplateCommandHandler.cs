using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SaveAsTemplate;

public sealed class SaveAsTemplateCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<SaveAsTemplateCommand, UserTemplateDto>
{
    protected override async Task<Result<UserTemplateDto>> HandleAsync(SaveAsTemplateCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var board = await ctx.AcquireRepository<IBoardRepository>().FindForUserAsync(input.BoardId, input.UserId, token);
            var content = board is null ? null : await ctx.AcquireRepository<IBoardContentRepository>().FindByBoardAsync(board.Id, token);
            if (board is null || content is null) return Result<UserTemplate>.Failure([BoardErrors.NotFound]);

            var created = UserTemplate.Create(input.UserId, input.Name ?? board.Name, content.Document, timeProvider);
            if (created.IsSuccess) await ctx.AcquireRepository<IUserTemplateRepository>().AddAsync(created.Value!, token);
            return created;
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(UserTemplateDto.From(result.Value!));
    }
}
