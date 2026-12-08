using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetMembers;

public sealed record GetMembersInput(Guid UserId, string Key);

/// <summary>A project's members with their roles, oldest first.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Read)]
public sealed class GetMembersQuery(GetMembersInput input) : QueryBase<GetMembersInput, IReadOnlyList<MemberDto>>(input);
