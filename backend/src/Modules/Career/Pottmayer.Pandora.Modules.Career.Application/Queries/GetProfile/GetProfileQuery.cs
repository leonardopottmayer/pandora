using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetProfile;

public sealed record GetProfileInput(Guid UserId);

/// <summary>The resume header; empty when never saved.</summary>
[RequiresPermission(CareerPermissions.Profile.Read)]
public sealed class GetProfileQuery(GetProfileInput input) : QueryBase<GetProfileInput, ProfileDto>(input);
