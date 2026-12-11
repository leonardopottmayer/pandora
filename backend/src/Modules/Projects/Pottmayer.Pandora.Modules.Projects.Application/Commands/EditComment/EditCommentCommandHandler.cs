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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.EditComment;

public sealed class EditCommentCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<EditCommentCommand, CommentDto>
{

    protected override async Task<Result<CommentDto>> HandleAsync(EditCommentCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!RichText.IsValid(input.Body)) return Fail(ItemErrors.InvalidRichText);
        if (RichText.ToText(input.Body).Length == 0) return Fail(ItemErrors.InvalidComment);

        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Member, token);
            if (access.IsFailure) return Result<ItemComment>.Failure([.. access.Errors]);

            var comments = ctx.AcquireRepository<IItemCommentRepository>();
            var comment = await comments.FindForItemAsync(access.Value.Item.Id, input.CommentId, token);
            if (comment is null || comment.DeletedAt is not null) return Result<ItemComment>.Failure([ItemErrors.CommentNotFound]);
            if (comment.AuthorId != input.UserId) return Result<ItemComment>.Failure([ItemErrors.NotCommentAuthor]);

            comment.Edit(input.Body, timeProvider);
            await comments.UpdateAsync(comment, token);
            return Result<ItemComment>.Success(comment);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(CommentDto.From(result.Value!));
    }
}
