using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.ApproveImport;

public sealed record ApproveImportInput(Guid UserId, Guid ImportId);

/// <summary>
/// Approves every pending draft of an import, parents first. A draft that cannot be approved (a field missing,
/// its parent rejected) stays pending for the user to fix; the result is the import's drafts.
/// </summary>
[RequiresPermission(CareerPermissions.Inbox.Update)]
public sealed class ApproveImportCommand(ApproveImportInput input) : CommandBase<ApproveImportInput, IReadOnlyList<DraftDto>>(input);
