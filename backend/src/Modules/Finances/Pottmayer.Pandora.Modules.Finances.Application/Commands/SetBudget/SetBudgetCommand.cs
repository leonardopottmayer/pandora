using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.SetBudget;

/// <param name="Month">Any day of the month the value starts in.</param>
/// <param name="Amount">The monthly budget; null removes it from that month on.</param>
public sealed record SetBudgetInput(Guid UserId, Guid CategoryId, string Currency, DateOnly Month, decimal? Amount);

/// <summary>Sets a category's monthly budget from a month on, keeping the months before as they were (OR-6).</summary>
[RequiresPermission(FinancesPermissions.Budgets.Update)]
public sealed class SetBudgetCommand(SetBudgetInput input) : CommandBase<SetBudgetInput, bool>(input);
