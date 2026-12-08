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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteComment;

public sealed class DeleteCommentCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<DeleteCommentCommand, bool>
{

    protected override async Task<Result<bool>> HandleAsync(DeleteCommentCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Member, token);
            if (access.IsFailure) return Result<bool>.Failure([.. access.Errors]);
            var (project, item) = access.Value;

            var comments = ctx.AcquireRepository<IItemCommentRepository>();
            var comment = await comments.FindForItemAsync(item.Id, input.CommentId, token);
            if (comment is null || comment.DeletedAt is not null) return Result<bool>.Failure([ItemErrors.CommentNotFound]);
            if (comment.AuthorId != input.UserId && project.RoleOf(input.UserId) != ProjectRole.Admin)
                return Result<bool>.Failure([ItemErrors.NotCommentAuthor]);

            comment.Delete(timeProvider);
            await comments.UpdateAsync(comment, token);
            await ctx.AcquireRepository<IItemRevisionRepository>().AddAsync(
                ItemRevision.Create(item.Id, input.UserId, [new FieldChange("comment", null, "deleted")], timeProvider), token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);
    }
}
