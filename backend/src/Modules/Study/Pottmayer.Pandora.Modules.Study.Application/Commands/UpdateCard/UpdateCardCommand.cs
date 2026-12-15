using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.UpdateCard;

/// <summary>The kind stays; the content (whole, in the kind's shape), grader and source page are replaced. The schedule is kept.</summary>
public sealed record UpdateCardInput(Guid UserId, Guid CardId, JsonObject Content, string? GraderKey, Guid? SourcePageId);

[RequiresPermission(StudyPermissions.Cards.Update)]
public sealed class UpdateCardCommand(UpdateCardInput input) : CommandBase<UpdateCardInput, CardDto>(input);
