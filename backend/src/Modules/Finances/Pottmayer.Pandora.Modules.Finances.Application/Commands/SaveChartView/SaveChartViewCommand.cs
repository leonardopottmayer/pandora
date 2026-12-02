using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.SaveChartView;

/// <param name="View">The chart type picked; null keeps the saved one.</param>
/// <param name="Collapsed">Whether the band is collapsed; null keeps the saved one.</param>
public sealed record SaveChartViewInput(Guid UserId, string CardKey, string? View, bool? Collapsed);

/// <summary>Remembers how the user wants one chart card drawn. The front owns which keys and views exist.</summary>
[RequiresPermission(FinancesPermissions.Analytics.Update)]
public sealed class SaveChartViewCommand(SaveChartViewInput input) : CommandBase<SaveChartViewInput, ChartViewDto>(input);
