using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.CreateFolder;

public sealed class CreateFolderCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<CreateFolderCommand, FolderDto>
{
    protected override async Task<Result<FolderDto>> HandleAsync(CreateFolderCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var folders = ctx.AcquireRepository<IFolderRepository>();
            if (input.ParentId is { } parent && (await folders.GetByIdAsync(parent, token))?.UserId != input.UserId)
                return Result<FolderDto>.Failure([BoardErrors.FolderNotFound]);
            var created = Folder.Create(input.UserId, input.ParentId, input.Name, timeProvider);
            if (created.IsFailure) return Result<FolderDto>.Failure(created.Errors);
            await folders.AddAsync(created.Value!, token);
            return Result<FolderDto>.Success(FolderDto.From(created.Value!));
        }, cancellationToken: ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
