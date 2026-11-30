using Pottmayer.Pandora.Modules.Assistant.Abstractions;
using Pottmayer.Pandora.Modules.Assistant.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Assistant.Application.Queries.GetUsage;

public sealed record GetUsageInput(Guid UserId);

[RequiresPermission(AssistantPermissions.Profile.Read)]
public sealed class GetUsageQuery(GetUsageInput input)
    : QueryBase<GetUsageInput, AssistantUsageDto>(input);
