using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Study.Application.Commands.AcceptDrafts;
using Pottmayer.Pandora.Modules.Study.Application.Commands.AddTopicSource;
using Pottmayer.Pandora.Modules.Study.Application.Commands.AnswerCard;
using Pottmayer.Pandora.Modules.Study.Application.Commands.CreateCard;
using Pottmayer.Pandora.Modules.Study.Application.Commands.CreateTopic;
using Pottmayer.Pandora.Modules.Study.Application.Commands.DeleteCard;
using Pottmayer.Pandora.Modules.Study.Application.Commands.DeleteTopic;
using Pottmayer.Pandora.Modules.Study.Application.Commands.DiscardDrafts;
using Pottmayer.Pandora.Modules.Study.Application.Commands.GenerateCards;
using Pottmayer.Pandora.Modules.Study.Application.Commands.MarkPagesSeen;
using Pottmayer.Pandora.Modules.Study.Application.Commands.RemoveTopicSource;
using Pottmayer.Pandora.Modules.Study.Application.Commands.SetCardStatus;
using Pottmayer.Pandora.Modules.Study.Application.Commands.SetTopicArchived;
using Pottmayer.Pandora.Modules.Study.Application.Commands.UndoReview;
using Pottmayer.Pandora.Modules.Study.Application.Commands.UpdateCard;
using Pottmayer.Pandora.Modules.Study.Application.Commands.UpdateSettings;
using Pottmayer.Pandora.Modules.Study.Application.Commands.SuggestTopics;
using Pottmayer.Pandora.Modules.Study.Application.Commands.WriteStarterPage;
using Pottmayer.Pandora.Modules.Study.Application.Commands.UpdateTopic;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Queries.CheckAnswer;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetCardSource;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetCards;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetCatalog;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetSettings;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetToday;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetTopics;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetTopicSources;
using Pottmayer.Pandora.Modules.Study.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Study.Presentation.Controllers;

/// <summary>Study: topics with their Notes sources, cards, and the daily review.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/study")]
public sealed class StudyController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    /// <summary>The review methods, card kinds and graders available.</summary>
    [HttpGet("catalog")]
    [ProducesEnvelope<CatalogDto>]
    public async Task<IActionResult> GetCatalogAsync(CancellationToken ct)
        => (await sender.Send(new GetCatalogQuery(new GetCatalogInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpGet("today")]
    [ProducesEnvelope<TodayDto>]
    public async Task<IActionResult> GetTodayAsync([FromQuery] Guid? topicId = null, CancellationToken ct = default)
        => (await sender.Send(new GetTodayQuery(new GetTodayInput(UserId, topicId)), ct)).ToActionResult(errorMapper);

    /// <summary>The daily reminder and the limits a new topic starts with; the defaults when never saved.</summary>
    [HttpGet("settings")]
    [ProducesEnvelope<StudySettingsDto>]
    public async Task<IActionResult> GetSettingsAsync(CancellationToken ct)
        => (await sender.Send(new GetSettingsQuery(new GetSettingsInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpPut("settings")]
    [ProducesEnvelope<StudySettingsDto>]
    public async Task<IActionResult> UpdateSettingsAsync(UpdateSettingsRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateSettingsCommand(new UpdateSettingsInput(
            UserId, r.ReminderEnabled, r.ReminderTime, r.DefaultNewCardsPerDay, r.DefaultReviewsPerDay)), ct)).ToActionResult(errorMapper);

    [HttpGet("topics")]
    [ProducesEnvelope<IReadOnlyList<TopicDto>>]
    public async Task<IActionResult> GetTopicsAsync(CancellationToken ct)
        => (await sender.Send(new GetTopicsQuery(new GetTopicsInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpPost("topics")]
    [ProducesEnvelope<TopicDto>]
    public async Task<IActionResult> CreateTopicAsync(CreateTopicRequest r, CancellationToken ct)
        => (await sender.Send(new CreateTopicCommand(new CreateTopicInput(
            UserId, r.Name, r.Description, r.Icon, r.Color, r.NewCardsPerDay, r.ReviewsPerDay, r.SchedulerKey, r.ParentId)), ct)).ToActionResult(errorMapper);

    [HttpPut("topics/{id:guid}")]
    [ProducesEnvelope<TopicDto>]
    public async Task<IActionResult> UpdateTopicAsync(Guid id, UpdateTopicRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateTopicCommand(new UpdateTopicInput(
            UserId, id, r.Name, r.Description, r.Icon, r.Color, r.NewCardsPerDay, r.ReviewsPerDay, r.SchedulerKey, r.ParentId)), ct)).ToActionResult(errorMapper);

    [HttpPost("topics/suggestions")]
    [ProducesEnvelope<IReadOnlyList<TopicSuggestionDto>>]
    public async Task<IActionResult> SuggestTopicsAsync(SuggestTopicsRequest r, CancellationToken ct)
        => (await sender.Send(new SuggestTopicsCommand(new SuggestTopicsInput(UserId, r.ParentId)), ct)).ToActionResult(errorMapper);

    [HttpPost("topics/{id:guid}/starter-page")]
    [ProducesEnvelope<TopicSourceDto>]
    public async Task<IActionResult> WriteStarterPageAsync(Guid id, WriteStarterPageRequest r, CancellationToken ct)
        => (await sender.Send(new WriteStarterPageCommand(new WriteStarterPageInput(UserId, id, r.FolderId)), ct)).ToActionResult(errorMapper);

    [HttpPost("topics/{id:guid}/archive")]
    [ProducesEnvelope<TopicDto>]
    public async Task<IActionResult> ArchiveTopicAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new SetTopicArchivedCommand(new SetTopicArchivedInput(UserId, id, true)), ct)).ToActionResult(errorMapper);

    [HttpPost("topics/{id:guid}/unarchive")]
    [ProducesEnvelope<TopicDto>]
    public async Task<IActionResult> UnarchiveTopicAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new SetTopicArchivedCommand(new SetTopicArchivedInput(UserId, id, false)), ct)).ToActionResult(errorMapper);

    [HttpDelete("topics/{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteTopicAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteTopicCommand(new DeleteTopicInput(UserId, id)), ct)).ToActionResult(errorMapper);

    [HttpGet("topics/{id:guid}/sources")]
    [ProducesEnvelope<IReadOnlyList<TopicSourceDto>>]
    public async Task<IActionResult> GetSourcesAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new GetTopicSourcesQuery(new GetTopicSourcesInput(UserId, id)), ct)).ToActionResult(errorMapper);

    [HttpPost("topics/{id:guid}/sources")]
    [ProducesEnvelope<TopicSourceDto>]
    public async Task<IActionResult> AddSourceAsync(Guid id, AddTopicSourceRequest r, CancellationToken ct)
        => (await sender.Send(new AddTopicSourceCommand(new AddTopicSourceInput(UserId, id, r.Kind, r.NotesId, r.IncludeChildren)), ct))
            .ToActionResult(errorMapper);

    [HttpDelete("topics/{id:guid}/sources/{sourceId:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> RemoveSourceAsync(Guid id, Guid sourceId, CancellationToken ct)
        => (await sender.Send(new RemoveTopicSourceCommand(new RemoveTopicSourceInput(UserId, id, sourceId)), ct)).ToActionResult(errorMapper);

    [HttpGet("topics/{id:guid}/cards")]
    [ProducesEnvelope<IReadOnlyList<CardDto>>]
    public async Task<IActionResult> GetCardsAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new GetCardsQuery(new GetCardsInput(UserId, id)), ct)).ToActionResult(errorMapper);

    [HttpPost("topics/{id:guid}/cards")]
    [ProducesEnvelope<CardDto>]
    public async Task<IActionResult> CreateCardAsync(Guid id, CreateCardRequest r, CancellationToken ct)
        => (await sender.Send(new CreateCardCommand(new CreateCardInput(UserId, id, r.Kind, r.Content, r.GraderKey, r.SourcePageId)), ct))
            .ToActionResult(errorMapper);

    /// <summary>Drafts cards from one page of the topic's sources with the Assistant.</summary>
    [HttpPost("topics/{id:guid}/generate")]
    [ProducesEnvelope<GenerateCardsDto>]
    public async Task<IActionResult> GenerateCardsAsync(Guid id, GenerateCardsRequest r, CancellationToken ct)
        => (await sender.Send(new GenerateCardsCommand(new GenerateCardsInput(UserId, id, r.PageId, r.Kinds ?? [], r.PerPage)), ct))
            .ToActionResult(errorMapper);

    [HttpPost("topics/{id:guid}/drafts/accept")]
    [ProducesEnvelope<IReadOnlyList<CardDto>>]
    public async Task<IActionResult> AcceptDraftsAsync(Guid id, CardIdsRequest r, CancellationToken ct)
        => (await sender.Send(new AcceptDraftsCommand(new AcceptDraftsInput(UserId, id, r.CardIds ?? [])), ct)).ToActionResult(errorMapper);

    [HttpPost("topics/{id:guid}/drafts/discard")]
    [ProducesEnvelope<int>]
    public async Task<IActionResult> DiscardDraftsAsync(Guid id, CardIdsRequest r, CancellationToken ct)
        => (await sender.Send(new DiscardDraftsCommand(new DiscardDraftsInput(UserId, id, r.CardIds ?? [])), ct)).ToActionResult(errorMapper);

    /// <summary>Source pages stop showing as changed until they change again.</summary>
    [HttpPost("topics/{id:guid}/pages/seen")]
    [ProducesEnvelope<int>]
    public async Task<IActionResult> MarkPagesSeenAsync(Guid id, PageIdsRequest r, CancellationToken ct)
        => (await sender.Send(new MarkPagesSeenCommand(new MarkPagesSeenInput(UserId, id, r.PageIds ?? [])), ct)).ToActionResult(errorMapper);

    [HttpPut("cards/{id:guid}")]
    [ProducesEnvelope<CardDto>]
    public async Task<IActionResult> UpdateCardAsync(Guid id, UpdateCardRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateCardCommand(new UpdateCardInput(UserId, id, r.Content, r.GraderKey, r.SourcePageId)), ct))
            .ToActionResult(errorMapper);

    [HttpPost("cards/{id:guid}/status")]
    [ProducesEnvelope<CardDto>]
    public async Task<IActionResult> SetCardStatusAsync(Guid id, SetCardStatusRequest r, CancellationToken ct)
        => (await sender.Send(new SetCardStatusCommand(new SetCardStatusInput(UserId, id, r.Status)), ct)).ToActionResult(errorMapper);

    [HttpDelete("cards/{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteCardAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteCardCommand(new DeleteCardInput(UserId, id)), ct)).ToActionResult(errorMapper);

    /// <summary>Grades an answer and reveals the card; nothing is stored.</summary>
    [HttpPost("cards/{id:guid}/check")]
    [ProducesEnvelope<CheckAnswerDto>]
    public async Task<IActionResult> CheckAnswerAsync(Guid id, CheckAnswerRequest r, CancellationToken ct)
        => (await sender.Send(new CheckAnswerQuery(new CheckAnswerInput(UserId, id, r.Answer)), ct)).ToActionResult(errorMapper);

    /// <summary>The card's source excerpt: its page and the text of the blocks it comes from.</summary>
    [HttpGet("cards/{id:guid}/source")]
    [ProducesEnvelope<CardSourceDto>]
    public async Task<IActionResult> GetCardSourceAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new GetCardSourceQuery(new GetCardSourceInput(UserId, id)), ct)).ToActionResult(errorMapper);

    [HttpPost("cards/{id:guid}/reviews")]
    [ProducesEnvelope<AnswerDto>]
    public async Task<IActionResult> AnswerCardAsync(Guid id, AnswerCardRequest r, CancellationToken ct)
        => (await sender.Send(new AnswerCardCommand(new AnswerCardInput(
            UserId, id, r.Rating, r.Answer, r.SuggestedRating, r.Feedback, r.DurationMs)), ct)).ToActionResult(errorMapper);

    [HttpPost("reviews/{id:guid}/undo")]
    [ProducesEnvelope<CardDto>]
    public async Task<IActionResult> UndoReviewAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new UndoReviewCommand(new UndoReviewInput(UserId, id)), ct)).ToActionResult(errorMapper);
}
