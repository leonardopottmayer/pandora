using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Pandora.Modules.Files.Domain.Errors;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Files.Application.Commands.ChangeTag;

public sealed class ChangeTagCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<ChangeTagCommand, TagDto>
{
    protected override async Task<Result<TagDto>> HandleAsync(ChangeTagCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!input.Delete && (!Tag.IsValidName(input.Name) || !Tag.IsValidColor(input.Color))) return Fail(LibraryErrors.InvalidTag);

        var result = await factory.ExecuteAsync(FilesModule.DatabaseKey, async (ctx, token) =>
        {
            var tags = ctx.AcquireRepository<ITagRepository>();
            var tag = input.TagId is { } id ? await tags.FindForUserAsync(id, input.UserId, token) : null;
            if (input.TagId is not null && tag is null) return Result<TagDto>.Failure([LibraryErrors.TagNotFound]);

            if (input.Delete)
            {
                if (tag is null) return Result<TagDto>.Failure([LibraryErrors.TagNotFound]);
                await tags.RemoveAsync(tag, token);
                return Result<TagDto>.Success(TagDto.From(tag));
            }

            if (await tags.NameExistsAsync(input.UserId, input.Name!, tag?.Id, token))
                return Result<TagDto>.Failure([LibraryErrors.TagExists]);

            if (tag is null)
            {
                tag = Tag.Create(input.UserId, input.Name!, input.Color, timeProvider.GetUtcNow());
                await tags.AddAsync(tag, token);
            }
            else
            {
                tag.Update(input.Name!, input.Color);
                await tags.UpdateAsync(tag, token);
            }
            return Result<TagDto>.Success(TagDto.From(tag));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
