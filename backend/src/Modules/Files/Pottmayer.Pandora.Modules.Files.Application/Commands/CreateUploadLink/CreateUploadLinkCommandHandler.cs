using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Pandora.Modules.Files.Application.Library;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Pandora.Modules.Files.Domain.Errors;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Files.Application.Commands.CreateUploadLink;

public sealed class CreateUploadLinkCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<CreateUploadLinkCommand, UploadLinkDto>
{
    protected override async Task<Result<UploadLinkDto>> HandleAsync(CreateUploadLinkCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var token = UploadLinkTokens.Generate();

        var result = await factory.ExecuteAsync(FilesModule.DatabaseKey, async (ctx, cancel) =>
        {
            if (input.FolderId is { } folderId
                && await ctx.AcquireRepository<ILibraryFolderRepository>().FindForUserAsync(folderId, input.UserId, cancel) is null)
                return Result<UploadLinkDto>.Failure([LibraryErrors.FolderNotFound]);

            var link = UploadLink.Issue(input.UserId, input.FolderId, UploadLinkTokens.Hash(token), timeProvider.GetUtcNow());
            await ctx.AcquireRepository<IUploadLinkRepository>().AddAsync(link, cancel);
            return Result<UploadLinkDto>.Success(new UploadLinkDto(token, link.ExpiresAt));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
