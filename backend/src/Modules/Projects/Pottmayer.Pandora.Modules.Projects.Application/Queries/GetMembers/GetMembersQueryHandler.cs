using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetMembers;

public sealed class GetMembersQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetMembersQuery, IReadOnlyList<MemberDto>>
{
    protected override async Task<Result<IReadOnlyList<MemberDto>>> HandleAsync(GetMembersQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            return access.IsFailure
                ? Result<IReadOnlyList<MemberDto>>.Failure([.. access.Errors])
                : Result<IReadOnlyList<MemberDto>>.Success([.. access.Value!.Members.OrderBy(m => m.AddedAt)
                    .Select(m => new MemberDto(m.UserId, m.Role.Value, m.UserId == input.UserId))]);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
