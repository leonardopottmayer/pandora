using System.ComponentModel;
using System.Text.Json.Nodes;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Commands.AcceptDrafts;
using Pottmayer.Pandora.Modules.Study.Application.Commands.CreateCard;
using Pottmayer.Pandora.Modules.Study.Application.Commands.DeleteCard;
using Pottmayer.Pandora.Modules.Study.Application.Commands.DiscardDrafts;
using Pottmayer.Pandora.Modules.Study.Application.Commands.GenerateCards;
using Pottmayer.Pandora.Modules.Study.Application.Commands.MarkPagesSeen;
using Pottmayer.Pandora.Modules.Study.Application.Commands.SetCardStatus;
using Pottmayer.Pandora.Modules.Study.Application.Commands.UpdateCard;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetCards;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Study.Presentation.Mcp;

/// <summary>Study cards, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class StudyCardTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string Shapes =
        "content by kind: basic {front, back}; multiple-choice {question, options[2-10], correct[option indexes], explanation?}; "
        + "short-answer {question, answer, accept[]?}; explain {prompt, keyPoints[]}. Plain text with light markdown.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "study_list_cards", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists a topic's cards, any status, with their content and when each is due.")]
    [RequiresPermission(StudyPermissions.Cards.Read)]
    public async Task<IReadOnlyList<CardDto>> ListAsync(Guid topicId, CancellationToken ct = default) =>
        (await sender.Send(new GetCardsQuery(new GetCardsInput(UserId, topicId)), ct)).Unwrap();

    [McpServerTool(Name = "study_create_card", OpenWorld = false, UseStructuredContent = true)]
    [Description("Writes a card on a topic; it is due at once as a new card. " + Shapes)]
    [RequiresPermission(StudyPermissions.Cards.Create)]
    public async Task<CardDto> CreateAsync(
        Guid topicId,
        [Description("basic, multiple-choice, short-answer or explain.")] string kind,
        JsonObject content,
        [Description("self or exact; null uses the kind's default.")] string? graderKey = null,
        [Description("The Notes page the card comes from.")] Guid? sourcePageId = null,
        CancellationToken ct = default) =>
        (await sender.Send(new CreateCardCommand(new CreateCardInput(UserId, topicId, kind, content, graderKey, sourcePageId)), ct)).Unwrap();

    [McpServerTool(Name = "study_update_card", OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a card's whole content, grader and source page; the kind and schedule stay. " + Shapes)]
    [RequiresPermission(StudyPermissions.Cards.Update)]
    public async Task<CardDto> UpdateAsync(
        Guid cardId, JsonObject content, string? graderKey = null, Guid? sourcePageId = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateCardCommand(new UpdateCardInput(UserId, cardId, content, graderKey, sourcePageId)), ct)).Unwrap();

    [McpServerTool(Name = "study_set_card_status", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Sets a card active, suspended (out of the reviews for now) or archived (kept, never shown).")]
    [RequiresPermission(StudyPermissions.Cards.Update)]
    public async Task<CardDto> SetStatusAsync(Guid cardId, string status, CancellationToken ct = default) =>
        (await sender.Send(new SetCardStatusCommand(new SetCardStatusInput(UserId, cardId, status)), ct)).Unwrap();

    [McpServerTool(Name = "study_delete_card", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a card with its review history. Archiving keeps them.")]
    [RequiresPermission(StudyPermissions.Cards.Delete)]
    public async Task<bool> DeleteAsync(Guid cardId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteCardCommand(new DeleteCardInput(UserId, cardId)), ct)).Unwrap();

    [McpServerTool(Name = "study_generate_cards", OpenWorld = true, UseStructuredContent = true)]
    [Description("Has the user's Assistant draft cards from one page of the topic's sources (study_list_sources lists them). "
        + "The cards come back as drafts, kept out of the reviews until study_accept_drafts; repeats of the topic's questions are dropped. "
        + "Write cards yourself with study_create_card instead when you already have the page's text.")]
    [RequiresPermission(StudyPermissions.Cards.Create)]
    public async Task<GenerateCardsDto> GenerateAsync(
        Guid topicId,
        Guid pageId,
        [Description("The kinds wanted: basic, multiple-choice, short-answer, explain.")] IReadOnlyList<string> kinds,
        [Description("About how many cards, 1 to 20.")] int perPage = 5,
        CancellationToken ct = default) =>
        (await sender.Send(new GenerateCardsCommand(new GenerateCardsInput(UserId, topicId, pageId, kinds, perPage)), ct)).Unwrap();

    [McpServerTool(Name = "study_accept_drafts", OpenWorld = false, UseStructuredContent = true)]
    [Description("Draft cards of a topic become active and due now. Fails without changes if any id is not a draft of the topic.")]
    [RequiresPermission(StudyPermissions.Cards.Update)]
    public async Task<IReadOnlyList<CardDto>> AcceptDraftsAsync(Guid topicId, IReadOnlyList<Guid> cardIds, CancellationToken ct = default) =>
        (await sender.Send(new AcceptDraftsCommand(new AcceptDraftsInput(UserId, topicId, cardIds)), ct)).Unwrap();

    [McpServerTool(Name = "study_discard_drafts", Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes draft cards of a topic; returns how many. Fails without changes if any id is not a draft of the topic.")]
    [RequiresPermission(StudyPermissions.Cards.Delete)]
    public async Task<int> DiscardDraftsAsync(Guid topicId, IReadOnlyList<Guid> cardIds, CancellationToken ct = default) =>
        (await sender.Send(new DiscardDraftsCommand(new DiscardDraftsInput(UserId, topicId, cardIds)), ct)).Unwrap();

    [McpServerTool(Name = "study_mark_pages_seen", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Source pages of a topic stop showing as changed until they change again; returns how many were marked.")]
    [RequiresPermission(StudyPermissions.Topics.Update)]
    public async Task<int> MarkPagesSeenAsync(Guid topicId, IReadOnlyList<Guid> pageIds, CancellationToken ct = default) =>
        (await sender.Send(new MarkPagesSeenCommand(new MarkPagesSeenInput(UserId, topicId, pageIds)), ct)).Unwrap();
}
