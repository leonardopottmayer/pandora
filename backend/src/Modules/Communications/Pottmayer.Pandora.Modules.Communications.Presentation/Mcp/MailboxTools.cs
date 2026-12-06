using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Communications.Abstractions;
using Pottmayer.Pandora.Modules.Communications.Application.Commands.ConnectMailbox;
using Pottmayer.Pandora.Modules.Communications.Application.Commands.DeleteMailbox;
using Pottmayer.Pandora.Modules.Communications.Application.Commands.SyncMailboxNow;
using Pottmayer.Pandora.Modules.Communications.Application.Commands.UpdateMailbox;
using Pottmayer.Pandora.Modules.Communications.Application.Dtos;
using Pottmayer.Pandora.Modules.Communications.Application.Queries.GetMailboxes;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Communications.Presentation.Mcp;

/// <summary>The user's connected mailboxes, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class MailboxTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "communications_list_mailboxes", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's mailboxes with their ids and sync status.")]
    [RequiresPermission(CommunicationsPermissions.Mailboxes.Read)]
    public async Task<IReadOnlyList<MailboxDto>> ListAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetMailboxesQuery(new GetMailboxesInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "communications_connect_mailbox", OpenWorld = true, UseStructuredContent = true)]
    [Description("Connects a mailbox of an account already connected in Integrations (Gmail through Google, or IMAP/SMTP such as Titan).")]
    [RequiresPermission(CommunicationsPermissions.Mailboxes.Create)]
    public async Task<MailboxDto> ConnectAsync(
        [Description("The Integrations account id.")] Guid externalAccountId, [Description("gmail, titan or imap.")] string? provider = null,
        string? address = null, string? displayName = null,
        [Description("For imap only.")] string? imapHost = null, int? imapPort = null, string? smtpHost = null, int? smtpPort = null, CancellationToken ct = default) =>
        (await sender.Send(new ConnectMailboxCommand(new ConnectMailboxInput(
            UserId, provider, externalAccountId, address, displayName, imapHost, imapPort, smtpHost, smtpPort)), ct)).Unwrap();

    [McpServerTool(Name = "communications_update_mailbox", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Changes a mailbox's display name and, for IMAP, its servers; null fields stay as they are.")]
    [RequiresPermission(CommunicationsPermissions.Mailboxes.Update)]
    public async Task<MailboxDto> UpdateAsync(
        Guid id, string? displayName = null, string? imapHost = null, int? imapPort = null,
        string? smtpHost = null, int? smtpPort = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateMailboxCommand(new UpdateMailboxInput(UserId, id, displayName, imapHost, imapPort, smtpHost, smtpPort)), ct)).Unwrap();

    [McpServerTool(Name = "communications_sync_mailbox", Idempotent = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("Fetches new mail for a mailbox now.")]
    [RequiresPermission(CommunicationsPermissions.Mailboxes.Update)]
    public async Task<MailboxDto> SyncAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SyncMailboxNowCommand(new SyncMailboxNowInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "communications_delete_mailbox", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Disconnects a mailbox and drops its copied messages from Pandora; the mail on the provider stays.")]
    [RequiresPermission(CommunicationsPermissions.Mailboxes.Delete)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteMailboxCommand(new DeleteMailboxInput(UserId, id)), ct)).Unwrap();
}
