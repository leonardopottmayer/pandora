using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdatePosition;

public sealed record UpdatePositionInput(Guid UserId, Guid PositionId, Guid CompanyId, string Title, string EmploymentType, string? WorkMode, DateOnly StartDate, DateOnly? EndDate, string? Summary, Guid? NotesPageId, IReadOnlyList<Guid>? TechnologyIds);

/// <summary>Replaces a position's fields and technologies; it may move to another of the user's companies.</summary>
[RequiresPermission(CareerPermissions.Positions.Update)]
public sealed class UpdatePositionCommand(UpdatePositionInput input) : CommandBase<UpdatePositionInput, PositionDto>(input);
