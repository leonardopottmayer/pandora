using System.Text.Json;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.AddComment;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using static Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands.ToolArguments;
using static Pottmayer.Pandora.Modules.Projects.Application.Assistant.WorkItemArguments;

namespace Pottmayer.Pandora.Modules.Projects.Application.Assistant;

/// <summary><c>comment_work_item</c>: "comenta no PAN-7: testado em produção", through <see cref="AddCommentCommand"/>.</summary>
public sealed class CommentWorkItemTool(ISender sender) : IAssistantTargetedTool
{
    public IReadOnlyList<string> Permissions { get; } =
        [ProjectsPermissions.Projects.Read, ProjectsPermissions.Items.Read, ProjectsPermissions.Items.Update];

    public AssistantDomain Domain => AssistantDomain.Projects;

    public AssistantCommandDescriptor Descriptor { get; } = new(
        Name: "comment_work_item",
        Description: "Adds a comment to a work item's discussion in Projects.",
        ParametersJsonSchema: $$"""
        {
          "type": "object",
          "properties": {
            {{TargetSchema}},
            "text": { "type": "string", "description": "The comment, as plain text." }
          },
          "required": ["text"]
        }
        """,
        Confirmation: ConfirmationPolicy.WhenAmbiguous,
        Examples:
        [
            new AssistantCommandExample("comment on PAN-7: tested in production", """{ "item": "PAN-7", "text": "Tested in production." }"""),
        ]);

    public string Describe(AssistantToolContext context, JsonElement arguments) => context.Text(
        $"Comentar em {TargetName(arguments, "item")}: \"{RequiredString(arguments, "text")}\"?",
        $"Comment on {TargetName(arguments, "item")}: \"{RequiredString(arguments, "text")}\"?");

    public async Task<(ListedItem? Target, string? Problem)> FindTargetAsync(
        AssistantToolContext context, JsonElement arguments, CancellationToken ct = default) =>
        AsTarget(await FindAsync(sender, context, arguments, ct));

    public async Task<AssistantCommandOutcome> ExecuteAsync(AssistantToolContext context, JsonElement arguments, CancellationToken ct = default)
    {
        var text = RequiredString(arguments, "text");
        var (item, problem) = await FindAsync(sender, context, arguments, ct);
        if (item is null)
            return AssistantCommandOutcome.Failed(problem!);

        var result = await sender.Send(new AddCommentCommand(new AddCommentInput(context.UserId, item.Key, RichText.FromText(text))), ct);
        return result.IsSuccess
            ? AssistantCommandOutcome.Ok(context.Text($"Comentei em {item.Key}.", $"Commented on {item.Key}."))
            : AssistantCommandOutcome.Failed(string.Join("; ", result.Errors.Select(e => e.Message)));
    }
}
