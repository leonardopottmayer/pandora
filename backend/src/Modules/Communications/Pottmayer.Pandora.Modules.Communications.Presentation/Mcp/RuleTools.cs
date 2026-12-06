using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Communications.Abstractions;
using Pottmayer.Pandora.Modules.Communications.Application.Commands.ManageRules;
using Pottmayer.Pandora.Modules.Communications.Application.Dtos;
using Pottmayer.Pandora.Modules.Communications.Application.Queries.GetRules;
using Pottmayer.Pandora.Modules.Communications.Domain.Entities;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Communications.Presentation.Mcp;

/// <summary>The rules that sort the user's incoming mail, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class RuleTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "communications_list_rules", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists a mailbox's rules in the order they run.")]
    [RequiresPermission(CommunicationsPermissions.Rules.Read)]
    public async Task<IReadOnlyList<RuleDto>> ListAsync(Guid mailboxId, CancellationToken ct = default) =>
        (await sender.Send(new GetRulesQuery(new GetRulesInput(UserId, mailboxId)), ct)).Unwrap();

    [McpServerTool(Name = "communications_create_rule", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a rule at the end of a mailbox's list; answers the mailbox's rules.")]
    [RequiresPermission(CommunicationsPermissions.Rules.Update)]
    public async Task<IReadOnlyList<RuleDto>> CreateAsync(
        Guid mailboxId, string name, [Description("Conditions, all of which must match: kind from, to, subject, has-words, has-attachment or provider-query, with a value.")] IReadOnlyList<MailRuleCondition> conditions,
        [Description("Actions: kind add-label or move (with labelId), archive, mark-read, star or trash.")] IReadOnlyList<MailRuleAction> actions, CancellationToken ct = default) =>
        (await sender.Send(new CreateRuleCommand(new CreateRuleInput(UserId, mailboxId, name, [.. conditions], [.. actions])), ct)).Unwrap();

    [McpServerTool(Name = "communications_update_rule", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a rule's name, conditions, actions and whether it runs; answers the mailbox's rules.")]
    [RequiresPermission(CommunicationsPermissions.Rules.Update)]
    public async Task<IReadOnlyList<RuleDto>> UpdateAsync(
        Guid id, string name, [Description("Conditions, all of which must match: kind from, to, subject, has-words, has-attachment or provider-query, with a value.")] IReadOnlyList<MailRuleCondition> conditions,
        [Description("Actions: kind add-label or move (with labelId), archive, mark-read, star or trash.")] IReadOnlyList<MailRuleAction> actions, bool isEnabled = true, CancellationToken ct = default) =>
        (await sender.Send(new UpdateRuleCommand(new UpdateRuleInput(UserId, id, name, [.. conditions], [.. actions], isEnabled)), ct)).Unwrap();

    [McpServerTool(Name = "communications_reorder_rules", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Sets the order a mailbox's rules run in; send every rule id.")]
    [RequiresPermission(CommunicationsPermissions.Rules.Update)]
    public async Task<IReadOnlyList<RuleDto>> ReorderAsync(Guid mailboxId, IReadOnlyList<Guid> ruleIds, CancellationToken ct = default) =>
        (await sender.Send(new ReorderRulesCommand(new ReorderRulesInput(UserId, mailboxId, ruleIds)), ct)).Unwrap();

    [McpServerTool(Name = "communications_delete_rule", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a rule; answers the mailbox's rules.")]
    [RequiresPermission(CommunicationsPermissions.Rules.Update)]
    public async Task<IReadOnlyList<RuleDto>> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteRuleCommand(new DeleteRuleInput(UserId, id)), ct)).Unwrap();
}
