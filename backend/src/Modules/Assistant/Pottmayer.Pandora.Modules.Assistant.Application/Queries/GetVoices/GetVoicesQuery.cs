using Pottmayer.Pandora.Modules.Assistant.Abstractions;
using Pottmayer.Pandora.Modules.Assistant.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Assistant.Application.Queries.GetVoices;

public sealed record GetVoicesInput(Guid UserId);

[RequiresPermission(AssistantPermissions.Profile.Read)]
public sealed class GetVoicesQuery(GetVoicesInput input) : QueryBase<GetVoicesInput, IReadOnlyList<VoiceDto>>(input);
