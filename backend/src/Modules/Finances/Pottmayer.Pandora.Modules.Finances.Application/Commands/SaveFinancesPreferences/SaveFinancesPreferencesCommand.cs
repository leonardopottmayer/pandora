using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.SaveFinancesPreferences;

public sealed record SaveFinancesPreferencesInput(Guid UserId, bool ReadReceiptsWithAi);

[RequiresPermission(FinancesPermissions.Preferences.Update)]
public sealed class SaveFinancesPreferencesCommand(SaveFinancesPreferencesInput input)
    : CommandBase<SaveFinancesPreferencesInput, FinancesPreferencesDto>(input);
