using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.ReorderFields;

public sealed class ReorderFieldsCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<ReorderFieldsCommand, IReadOnlyList<CustomFieldDto>>
{
    protected override async Task<Result<IReadOnlyList<CustomFieldDto>>> HandleAsync(ReorderFieldsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.ProjectKey, input.UserId, ProjectRole.Admin, token);
            if (access.IsFailure) return Result<IReadOnlyList<CustomField>>.Failure([.. access.Errors]);

            var fields = ctx.AcquireRepository<ICustomFieldRepository>();
            var existing = await fields.ListForProjectAsync(access.Value!.Id, token);
            if (input.Ids.Any(id => existing.All(f => f.Id != id))) return Result<IReadOnlyList<CustomField>>.Failure([FieldErrors.NotFound]);

            var ordered = input.Ids.Distinct().Select(id => existing.First(f => f.Id == id))
                .Concat(existing.Where(f => !input.Ids.Contains(f.Id)))
                .ToList();
            for (var i = 0; i < ordered.Count; i++) ordered[i].MoveTo(i);
            await fields.UpdateRangeAsync(ordered, token);
            return Result<IReadOnlyList<CustomField>>.Success(ordered);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok([.. result.Value!.Select(CustomFieldDto.From)]);
    }
}
