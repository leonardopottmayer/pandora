using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.AnswerCard;

/// <param name="Rating">The rating the user confirmed: again, hard, good or easy.</param>
/// <param name="SuggestedRating">What the grader had suggested, kept for the log.</param>
public sealed record AnswerCardInput(
    Guid UserId, Guid CardId, string Rating, string? Answer, string? SuggestedRating, string? Feedback, int? DurationMs);

/// <summary>Stores an answer and moves the card by the topic's method (spec §8.3).</summary>
[RequiresPermission(StudyPermissions.Reviews.Create)]
public sealed class AnswerCardCommand(AnswerCardInput input) : CommandBase<AnswerCardInput, AnswerDto>(input);
