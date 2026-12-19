using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateProfile;

public sealed record UpdateProfileInput(
    Guid UserId, string? FullName, string? Headline, string? Email, string? Phone, string? Location,
    IReadOnlyList<ProfileLink>? Links);

/// <summary>Replaces the resume header, creating it on the first save.</summary>
[RequiresPermission(CareerPermissions.Profile.Update)]
public sealed class UpdateProfileCommand(UpdateProfileInput input) : CommandBase<UpdateProfileInput, ProfileDto>(input);
