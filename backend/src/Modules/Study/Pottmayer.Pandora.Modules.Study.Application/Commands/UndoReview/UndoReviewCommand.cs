using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.UndoReview;

public sealed record UndoReviewInput(Guid UserId, Guid ReviewId);

/// <summary>Undoes a card's last answer (spec §8.4): it stays in the log as undone and the schedule is replayed without it.</summary>
[RequiresPermission(StudyPermissions.Reviews.Create)]
public sealed class UndoReviewCommand(UndoReviewInput input) : CommandBase<UndoReviewInput, CardDto>(input);
