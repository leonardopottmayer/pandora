using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetBurndown;

public sealed record GetBurndownInput(Guid UserId, string Key, Guid? IterationId, Guid? ReleaseId, string? Metric, bool Current = false);

/// <summary>A sprint's or a release's burndown and burnup (exactly one of the two): remaining, completed and scope per day, with the ideal line.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class GetBurndownQuery(GetBurndownInput input) : QueryBase<GetBurndownInput, BurndownDto>(input);
