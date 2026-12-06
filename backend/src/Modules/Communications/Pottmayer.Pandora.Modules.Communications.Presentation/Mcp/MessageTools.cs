using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Communications.Abstractions;
using Pottmayer.Pandora.Modules.Communications.Application.Commands.ApplyMessageAction;
using Pottmayer.Pandora.Modules.Communications.Application.Commands.OpenMessage;
using Pottmayer.Pandora.Modules.Communications.Application.Commands.SaveMessageToNotes;
using Pottmayer.Pandora.Modules.Communications.Application.Commands.SendMessage;
using Pottmayer.Pandora.Modules.Communications.Application.Dtos;
using Pottmayer.Pandora.Modules.Communications.Application.Mime;
using Pottmayer.Pandora.Modules.Communications.Application.Queries.GetComposeDraft;
using Pottmayer.Pandora.Modules.Communications.Application.Queries.ListMessages;
using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Communications.Presentation.Mcp;

/// <summary>The user's email messages, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class MessageTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "communications_list_messages", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists messages, newest first, with filters; pass the page's cursor as before for older ones.")]
    [RequiresPermission(CommunicationsPermissions.Messages.Read)]
    public async Task<MessagePageDto> ListAsync(
        Guid? mailboxId = null, Guid? labelId = null, bool? unread = null,
        [Description("Text searched in the sender, subject and body.")] string? search = null,
        [Description("Only the messages of one conversation.")] string? threadKey = null,
        [Description("The cursor of the previous page.")] string? before = null, int limit = 50, CancellationToken ct = default) =>
        (await sender.Send(new ListMessagesQuery(new ListMessagesInput(UserId, mailboxId, labelId, unread, search, threadKey, before, limit)), ct)).Unwrap();

    [McpServerTool(Name = "communications_open_message", Idempotent = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("Opens a message with its body and attachments list, and marks it read.")]
    [RequiresPermission(CommunicationsPermissions.Messages.Read)]
    public async Task<MessageDto> OpenAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new OpenMessageCommand(new OpenMessageInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "communications_apply_message_action", Idempotent = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("Applies an action to up to 100 messages of one mailbox: mark-read, mark-unread, star, unstar, archive, trash, move, add-label or remove-label.")]
    [RequiresPermission(CommunicationsPermissions.Messages.Update)]
    public async Task<IReadOnlyList<MessageSummaryDto>> ApplyAsync(
        Guid mailboxId, IReadOnlyList<Guid> messageIds, [Description("mark-read, mark-unread, star, unstar, archive, trash, move, add-label or remove-label.")] string action,
        [Description("For move, add-label and remove-label.")] Guid? labelId = null, CancellationToken ct = default) =>
        (await sender.Send(new ApplyMessageActionCommand(new ApplyMessageActionInput(UserId, mailboxId, messageIds, action, labelId)), ct)).Unwrap();

    [McpServerTool(Name = "communications_get_compose_draft", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The recipients, subject and quoted body to start a reply, reply-all or forward of a message.")]
    [RequiresPermission(CommunicationsPermissions.Messages.Send)]
    public async Task<ComposeDraft> DraftAsync(Guid id, [Description("reply, reply-all or forward.")] string mode, CancellationToken ct = default) =>
        (await sender.Send(new GetComposeDraftQuery(new GetComposeDraftInput(UserId, id, mode)), ct)).Unwrap();

    [McpServerTool(Name = "communications_send_message", Destructive = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("Sends an email from one of the user's mailboxes. It leaves Pandora and cannot be undone.")]
    [RequiresPermission(CommunicationsPermissions.Messages.Send)]
    public async Task<SentMessageDto> SendAsync(
        Guid mailboxId, IReadOnlyList<string> to, string? subject, string? textBody,
        IReadOnlyList<string>? cc = null, IReadOnlyList<string>? bcc = null, string? htmlBody = null,
        [Description("The message this answers.")] Guid? replyToId = null, [Description("The message this forwards.")] Guid? forwardOfId = null,
        [Description("Attachment ids of the forwarded message to send along.")] IReadOnlyList<string>? keepAttachmentIds = null,
        [Description("Any new id; sending again with the same key is refused, so a retry cannot send twice.")] Guid? sendKey = null, CancellationToken ct = default) =>
        (await sender.Send(new SendMessageCommand(new SendMessageInput(
            UserId, mailboxId, sendKey ?? Guid.NewGuid(), to, cc ?? [], bcc ?? [], subject, textBody, htmlBody,
            replyToId, forwardOfId, keepAttachmentIds ?? [], [])), ct)).Unwrap();

    [McpServerTool(Name = "communications_save_message_to_notes", OpenWorld = false, UseStructuredContent = true)]
    [Description("Saves a message as a Notes page; answers the page id.")]
    [RequiresPermission(NotesPermissions.Pages.Create)]
    [RequiresPermission(NotesPermissions.Pages.Read)]
    [RequiresPermission(NotesPermissions.Spaces.Read)]
    [RequiresPermission(NotesPermissions.Folders.Read)]
    public async Task<Guid> SaveToNotesAsync(Guid id, string? title = null, Guid? spaceId = null, Guid? folderId = null, CancellationToken ct = default) =>
        (await sender.Send(new SaveMessageToNotesCommand(new SaveMessageToNotesInput(UserId, id, title, spaceId, folderId)), ct)).Unwrap();
}
