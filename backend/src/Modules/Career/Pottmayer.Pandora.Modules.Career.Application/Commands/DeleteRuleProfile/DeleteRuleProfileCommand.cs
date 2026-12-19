using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteRuleProfile;

public sealed record DeleteRuleProfileInput(Guid UserId, Guid RuleProfileId);

/// <summary>Deletes a rule profile; documents keep their copy of its rules.</summary>
[RequiresPermission(CareerPermissions.Rules.Delete)]
public sealed class DeleteRuleProfileCommand(DeleteRuleProfileInput input) : CommandBase<DeleteRuleProfileInput, bool>(input);
