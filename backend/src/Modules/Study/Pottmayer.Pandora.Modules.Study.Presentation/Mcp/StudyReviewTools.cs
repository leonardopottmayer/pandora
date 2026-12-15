using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Commands.AnswerCard;
using Pottmayer.Pandora.Modules.Study.Application.Commands.UndoReview;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Queries.CheckAnswer;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetCardSource;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetToday;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Study.Presentation.Mcp;

/// <summary>The daily review, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class StudyReviewTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "study_get_today", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Today's review session in order (prompts only, no answers), per-topic counts, what is left beyond the limits, and the streak.")]
    [RequiresPermission(StudyPermissions.Reviews.Read)]
    public async Task<TodayDto> TodayAsync(Guid? topicId = null, CancellationToken ct = default) =>
        (await sender.Send(new GetTodayQuery(new GetTodayInput(UserId, topicId)), ct)).Unwrap();

    [McpServerTool(Name = "study_check_answer", ReadOnly = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("Grades the user's answer to a card and reveals the whole card. Short answer and explain cards are graded by the Assistant (graderFailed means the user rates alone). Stores nothing: confirm with study_answer_card.")]
    [RequiresPermission(StudyPermissions.Reviews.Create)]
    public async Task<CheckAnswerDto> CheckAsync(
        Guid cardId,
        [Description("multiple-choice: the chosen option indexes, comma-separated (\"0,2\"); short-answer or explain: the text; basic: omit.")]
        string? answer = null,
        CancellationToken ct = default) =>
        (await sender.Send(new CheckAnswerQuery(new CheckAnswerInput(UserId, cardId, answer)), ct)).Unwrap();

    [McpServerTool(Name = "study_answer_card", OpenWorld = false, UseStructuredContent = true)]
    [Description("Records the rating the user gave a card and schedules it by the topic's method. Returns the review id (for undo) and the next due date.")]
    [RequiresPermission(StudyPermissions.Reviews.Create)]
    public async Task<AnswerDto> AnswerAsync(
        Guid cardId,
        [Description("again, hard, good or easy, as the user confirmed it.")] string rating,
        string? answer = null,
        [Description("The rating study_check_answer suggested, if any.")] string? suggestedRating = null,
        [Description("The feedback study_check_answer gave, if any.")] string? feedback = null,
        CancellationToken ct = default) =>
        (await sender.Send(new AnswerCardCommand(new AnswerCardInput(UserId, cardId, rating, answer, suggestedRating, feedback, null)), ct)).Unwrap();

    [McpServerTool(Name = "study_get_card_source", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The card's Notes page and the text of the blocks it comes from (empty for a card written by hand). Use it after an 'again' to go over the material.")]
    [RequiresPermission(StudyPermissions.Cards.Read)]
    public async Task<CardSourceDto> SourceAsync(Guid cardId, CancellationToken ct = default) =>
        (await sender.Send(new GetCardSourceQuery(new GetCardSourceInput(UserId, cardId)), ct)).Unwrap();

    [McpServerTool(Name = "study_undo_review", OpenWorld = false, UseStructuredContent = true)]
    [Description("Undoes a card's last answer; the card is rescheduled as if it never happened.")]
    [RequiresPermission(StudyPermissions.Reviews.Create)]
    public async Task<CardDto> UndoAsync(Guid reviewId, CancellationToken ct = default) =>
        (await sender.Send(new UndoReviewCommand(new UndoReviewInput(UserId, reviewId)), ct)).Unwrap();
}
