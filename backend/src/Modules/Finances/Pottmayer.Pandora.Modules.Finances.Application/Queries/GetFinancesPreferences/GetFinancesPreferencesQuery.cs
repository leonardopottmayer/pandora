using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetFinancesPreferences;

public sealed record GetFinancesPreferencesInput(Guid UserId);

[RequiresPermission(FinancesPermissions.Preferences.Read)]
public sealed class GetFinancesPreferencesQuery(GetFinancesPreferencesInput input)
    : QueryBase<GetFinancesPreferencesInput, FinancesPreferencesDto>(input);
