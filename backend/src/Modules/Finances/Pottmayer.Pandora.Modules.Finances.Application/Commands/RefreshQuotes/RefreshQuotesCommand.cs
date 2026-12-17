using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.RefreshQuotes;

public sealed record RefreshQuotesInput(Guid UserId);

/// <summary>
/// The "Refresh quotes" button: fetches the user's prices and index rates now and writes their positions'
/// values, without waiting for the daily job. Once per 15 minutes per user, to spare the APIs' quota.
/// Returns how many values were written.
/// </summary>
[RequiresPermission(FinancesPermissions.Investments.Update)]
public sealed class RefreshQuotesCommand(RefreshQuotesInput input) : CommandBase<RefreshQuotesInput, int>(input);
