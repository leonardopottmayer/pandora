using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreatePosition;

public sealed record CreatePositionInput(Guid UserId, Guid CompanyId, string Title, string EmploymentType, string? WorkMode, DateOnly StartDate, DateOnly? EndDate, string? Summary, Guid? NotesPageId, IReadOnlyList<Guid>? TechnologyIds);

/// <summary>Creates a position at one of the user's companies, with its technologies.</summary>
[RequiresPermission(CareerPermissions.Positions.Create)]
public sealed class CreatePositionCommand(CreatePositionInput input) : CommandBase<CreatePositionInput, PositionDto>(input);
