using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Communications.Abstractions;
using Pottmayer.Pandora.Modules.Communications.Application.Commands.ManageLabels;
using Pottmayer.Pandora.Modules.Communications.Application.Dtos;
using Pottmayer.Pandora.Modules.Communications.Application.Queries.GetLabels;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Communications.Presentation.Mcp;

/// <summary>The labels (folders) of the user's mailboxes, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class LabelTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "communications_list_labels", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists a mailbox's labels.")]
    [RequiresPermission(CommunicationsPermissions.Labels.Read)]
    public async Task<IReadOnlyList<LabelDto>> ListAsync(Guid mailboxId, CancellationToken ct = default) =>
        (await sender.Send(new GetLabelsQuery(new GetLabelsInput(UserId, mailboxId)), ct)).Unwrap();

    [McpServerTool(Name = "communications_create_label", OpenWorld = true, UseStructuredContent = true)]
    [Description("Creates a label in a mailbox; answers the mailbox's labels.")]
    [RequiresPermission(CommunicationsPermissions.Labels.Update)]
    public async Task<IReadOnlyList<LabelDto>> CreateAsync(Guid mailboxId, string name, CancellationToken ct = default) =>
        (await sender.Send(new CreateLabelCommand(new CreateLabelInput(UserId, mailboxId, name)), ct)).Unwrap();

    [McpServerTool(Name = "communications_rename_label", Idempotent = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("Renames a label; answers the mailbox's labels.")]
    [RequiresPermission(CommunicationsPermissions.Labels.Update)]
    public async Task<IReadOnlyList<LabelDto>> RenameAsync(Guid id, string name, CancellationToken ct = default) =>
        (await sender.Send(new RenameLabelCommand(new RenameLabelInput(UserId, id, name)), ct)).Unwrap();

    [McpServerTool(Name = "communications_delete_label", Destructive = true, Idempotent = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("Deletes a label on the provider too; the messages stay. Answers the mailbox's labels.")]
    [RequiresPermission(CommunicationsPermissions.Labels.Update)]
    public async Task<IReadOnlyList<LabelDto>> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteLabelCommand(new DeleteLabelInput(UserId, id)), ct)).Unwrap();
}
