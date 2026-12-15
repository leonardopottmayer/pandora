using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.CreateCard;

/// <param name="Kind">basic, multiple-choice, short-answer or explain; the content follows it.</param>
/// <param name="GraderKey">Null uses the kind's default grader.</param>
/// <param name="SourcePageId">The Notes page the card comes from, if any.</param>
public sealed record CreateCardInput(Guid UserId, Guid TopicId, string Kind, JsonObject Content, string? GraderKey, Guid? SourcePageId);

/// <summary>Writes a card by hand. It is active at once and due now as a new card.</summary>
[RequiresPermission(StudyPermissions.Cards.Create)]
public sealed class CreateCardCommand(CreateCardInput input) : CommandBase<CreateCardInput, CardDto>(input);
