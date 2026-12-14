using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Queries.CheckAnswer;

/// <param name="Answer">The chosen option indexes ("0,2"), the typed text, or null to just show the answer.</param>
public sealed record CheckAnswerInput(Guid UserId, Guid CardId, string? Answer);

/// <summary>Grades an answer and reveals the card (spec §8.2). Nothing is stored until the user rates.</summary>
[RequiresPermission(StudyPermissions.Reviews.Create)]
public sealed class CheckAnswerQuery(CheckAnswerInput input) : QueryBase<CheckAnswerInput, CheckAnswerDto>(input);
