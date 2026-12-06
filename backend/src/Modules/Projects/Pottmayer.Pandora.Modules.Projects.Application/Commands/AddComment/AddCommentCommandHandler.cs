using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.AddComment;

public sealed class AddCommentCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<AddCommentCommand, CommentDto>
{

    protected override async Task<Result<CommentDto>> HandleAsync(AddCommentCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!RichText.IsValid(input.Body)) return Fail(ItemErrors.InvalidRichText);
        if (RichText.ToText(input.Body).Length == 0) return Fail(ItemErrors.InvalidComment);

        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Member, token);
            if (access.IsFailure) return Result<ItemComment>.Failure([.. access.Errors]);
            var (_, item) = access.Value;

            var comment = ItemComment.Create(item.Id, input.UserId, input.Body, timeProvider);
            await ctx.AcquireRepository<IItemCommentRepository>().AddAsync(comment, token);
            await ctx.AcquireRepository<IItemRevisionRepository>().AddAsync(
                ItemRevision.Create(item.Id, input.UserId, [new FieldChange("comment", null, "added")], timeProvider), token);
            return Result<ItemComment>.Success(comment);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(CommentDto.From(result.Value!));
    }
}
