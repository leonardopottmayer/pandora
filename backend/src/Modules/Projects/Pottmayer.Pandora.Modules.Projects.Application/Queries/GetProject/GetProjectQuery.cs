using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetProject;

public sealed record GetProjectInput(Guid UserId, string Key);

/// <summary>A project with its process: levels, item types and their states.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Read)]
public sealed class GetProjectQuery(GetProjectInput input) : QueryBase<GetProjectInput, ProjectDetailDto>(input);
