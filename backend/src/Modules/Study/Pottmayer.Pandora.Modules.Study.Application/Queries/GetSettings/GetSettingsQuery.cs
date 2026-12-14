using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Queries.GetSettings;

public sealed record GetSettingsInput(Guid UserId);

/// <summary>The user's Study settings, or the defaults when never saved.</summary>
[RequiresPermission(StudyPermissions.Topics.Read)]
public sealed class GetSettingsQuery(GetSettingsInput input) : QueryBase<GetSettingsInput, StudySettingsDto>(input);
