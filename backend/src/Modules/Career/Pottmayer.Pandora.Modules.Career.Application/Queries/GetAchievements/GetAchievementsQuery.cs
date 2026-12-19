using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetAchievements;

public sealed record GetAchievementsInput(Guid UserId);

/// <summary>Every achievement of the user, newest first, with sources and technologies.</summary>
[RequiresPermission(CareerPermissions.Achievements.Read)]
public sealed class GetAchievementsQuery(GetAchievementsInput input) : QueryBase<GetAchievementsInput, IReadOnlyList<AchievementDto>>(input);
