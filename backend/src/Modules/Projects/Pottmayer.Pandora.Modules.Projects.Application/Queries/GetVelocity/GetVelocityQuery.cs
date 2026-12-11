using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetVelocity;

public sealed record GetVelocityInput(Guid UserId, string Key, int? Count, string? Metric);

/// <summary>The committed and completed work of the last closed sprints (6 by default, at most 20).</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class GetVelocityQuery(GetVelocityInput input) : QueryBase<GetVelocityInput, VelocityDto>(input);
