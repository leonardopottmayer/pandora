using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateDocument;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateRuleProfile;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteDocument;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteRuleProfile;
using Pottmayer.Pandora.Modules.Career.Application.Commands.GenerateDocument;
using Pottmayer.Pandora.Modules.Career.Application.Commands.RefineDocument;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateDocument;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateRuleProfile;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Queries.CheckDocument;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetDocuments;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetRuleProfiles;
using Pottmayer.Pandora.Modules.Career.Domain.Services;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Mcp;

/// <summary>The career's rule profiles and documents as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class CareerDocumentTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string Language = "pt-BR or en.";
    private const string Format = "star, xyz or any: the format bullets must come from.";
    private const string Content = "The document JSON: {header:{fullName,headline,contacts:[{label,value}]}, summary, sections:[{kind:'experience', items:[{positionId,title,company,period,bullets:[{achievementId,text}]}]}, {kind:'skills', groups:[{label,items:[...]}]}, {kind:'education', items:[{credentialId,title,institution,period}]}, {kind:'text', title, body}]}. LinkedIn: sections headline and about {kind, body} and experience (items with bullets as the description's lines). GitHub: readme {kind, body (Markdown)} and repositories (items {title, description}). See pandora_guide(\"career\").";
    private const string Template = "classic, compact or two-column; resumes only, null for LinkedIn and GitHub.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "career_list_rule_profiles", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The user's writing rule profiles, by name.")]
    [RequiresPermission(CareerPermissions.Rules.Read)]
    public async Task<IReadOnlyList<RuleProfileDto>> ListRuleProfilesAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetRuleProfilesQuery(new GetRuleProfilesInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "career_create_rule_profile", OpenWorld = false, UseStructuredContent = true)]
    [Description("Saves a writing rule profile, e.g. \"Backend senior EN\".")]
    [RequiresPermission(CareerPermissions.Rules.Create)]
    public async Task<RuleProfileDto> CreateRuleProfileAsync(
        string name, [Description(Language)] string language, [Description(Format)] string achievementFormat = "any", bool requireMetric = false,
        int? maxPages = null, int? minAchievementsPerPosition = null, int? maxAchievementsPerPosition = null,
        [Description("Technology ids that must appear in the skills or a bullet.")] IReadOnlyList<Guid>? highlightTechnologyIds = null,
        [Description("Free instructions for whoever writes with it.")] string? instructions = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateRuleProfileCommand(new CreateRuleProfileInput(UserId, name, language, maxPages, minAchievementsPerPosition,
            maxAchievementsPerPosition, achievementFormat, requireMetric, highlightTechnologyIds, instructions)), ct)).Unwrap();

    [McpServerTool(Name = "career_update_rule_profile", OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a rule profile's rules: send the current values of the ones that do not change. Saved documents keep their copy.")]
    [RequiresPermission(CareerPermissions.Rules.Update)]
    public async Task<RuleProfileDto> UpdateRuleProfileAsync(
        Guid ruleProfileId, string name, [Description(Language)] string language, [Description(Format)] string achievementFormat, bool requireMetric,
        int? maxPages = null, int? minAchievementsPerPosition = null, int? maxAchievementsPerPosition = null,
        IReadOnlyList<Guid>? highlightTechnologyIds = null, string? instructions = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateRuleProfileCommand(new UpdateRuleProfileInput(UserId, ruleProfileId, name, language, maxPages,
            minAchievementsPerPosition, maxAchievementsPerPosition, achievementFormat, requireMetric, highlightTechnologyIds, instructions)), ct)).Unwrap();

    [McpServerTool(Name = "career_delete_rule_profile", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a rule profile; documents keep their copy of its rules.")]
    [RequiresPermission(CareerPermissions.Rules.Delete)]
    public async Task<bool> DeleteRuleProfileAsync(Guid ruleProfileId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteRuleProfileCommand(new DeleteRuleProfileInput(UserId, ruleProfileId)), ct)).Unwrap();

    [McpServerTool(Name = "career_list_documents", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The user's saved documents (resumes), the last changed first, with their content and the rules they followed.")]
    [RequiresPermission(CareerPermissions.Documents.Read)]
    public async Task<IReadOnlyList<DocumentDto>> ListDocumentsAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetDocumentsQuery(new GetDocumentsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "career_create_document", OpenWorld = false, UseStructuredContent = true)]
    [Description("Saves a resume, LinkedIn texts or a GitHub profile. It keeps a copy of the rule profile's rules (or of the copied document's).")]
    [RequiresPermission(CareerPermissions.Documents.Create)]
    public async Task<DocumentDto> CreateDocumentAsync(
        string title, [Description(Content)] JsonElement content, [Description(Template)] string? templateKey, [Description(Language)] string language,
        Guid? ruleProfileId = null, [Description("Why or for whom it was made.")] string? note = null,
        [Description("The job title or the posting it targets.")] string? target = null,
        [Description("The document it copies.")] Guid? copiedFromId = null,
        [Description("manual, or ai when the content came from career_generate_document or career_refine_document.")] string origin = "manual",
        [Description("resume, linkedin or github; it never changes.")] string kind = "resume", CancellationToken ct = default) =>
        (await sender.Send(new CreateDocumentCommand(new CreateDocumentInput(UserId, kind, title, note, target, templateKey, language, ruleProfileId,
            content.GetRawText(), copiedFromId, origin)), ct)).Unwrap();

    [McpServerTool(Name = "career_update_document", OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a document's fields and content: send the current values of the ones that do not change.")]
    [RequiresPermission(CareerPermissions.Documents.Update)]
    public async Task<DocumentDto> UpdateDocumentAsync(
        Guid documentId, string title, [Description(Content)] JsonElement content, [Description(Template)] string? templateKey,
        [Description(Language)] string language, Guid? ruleProfileId = null, string? note = null, string? target = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateDocumentCommand(new UpdateDocumentInput(UserId, documentId, title, note, target, templateKey, language,
            ruleProfileId, content.GetRawText())), ct)).Unwrap();

    [McpServerTool(Name = "career_delete_document", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a saved document.")]
    [RequiresPermission(CareerPermissions.Documents.Delete)]
    public async Task<bool> DeleteDocumentAsync(Guid documentId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteDocumentCommand(new DeleteDocumentInput(UserId, documentId)), ct)).Unwrap();

    [McpServerTool(Name = "career_check_document", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Checks a saved document against the rules it keeps: bullets per position, a number in every bullet, the achievement format, highlighted technologies. Warnings only; the page count is checked in the app.")]
    [RequiresPermission(CareerPermissions.Documents.Read)]
    public async Task<IReadOnlyList<DocumentWarning>> CheckDocumentAsync(Guid documentId, CancellationToken ct = default)
    {
        var documents = (await sender.Send(new GetDocumentsQuery(new GetDocumentsInput(UserId)), ct)).Unwrap();
        var document = documents.FirstOrDefault(d => d.Id == documentId);
        if (document?.Rules is null) return [];
        return (await sender.Send(new CheckDocumentQuery(new CheckDocumentInput(UserId, document.Content.GetRawText(), document.Rules)), ct)).Unwrap();
    }

    [McpServerTool(Name = "career_generate_document", ReadOnly = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("Asks Pandora's AI (Gemini, the user's key) to write a resume, the LinkedIn texts or the GitHub profile from the user's career records (never salaries) under a rule profile, aimed at a target. Returns the content and the rules it breaks; saves nothing: show it, then save with career_create_document (origin ai).")]
    [RequiresPermission(CareerPermissions.Documents.Create)]
    public async Task<GeneratedDocumentDto> GenerateDocumentAsync(
        [Description(Language)] string language, Guid? ruleProfileId = null,
        [Description("The job title or the pasted job posting.")] string? target = null,
        [Description("Extra instructions for this resume.")] string? instructions = null,
        [Description("Also send the Notes pages linked from companies, positions and projects.")] bool includeNotesPages = false,
        [Description("resume, linkedin (headline, about, experience) or github (profile README, pinned repository descriptions).")] string kind = "resume",
        CancellationToken ct = default) =>
        (await sender.Send(new GenerateDocumentCommand(new GenerateDocumentInput(UserId, kind, ruleProfileId, language, target, instructions, includeNotesPages)), ct)).Unwrap();

    [McpServerTool(Name = "career_refine_document", ReadOnly = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("Asks Pandora's AI to apply an instruction (\"shorter\", \"focus on leadership\") to resume content and returns the new content and warnings. Saves nothing.")]
    [RequiresPermission(CareerPermissions.Documents.Create)]
    public async Task<GeneratedDocumentDto> RefineDocumentAsync(
        [Description(Content)] JsonElement content, string instruction, [Description(Language)] string language,
        [Description("A rule profile whose rules the result is checked against.")] Guid? ruleProfileId = null, CancellationToken ct = default)
    {
        var rules = ruleProfileId is null ? null
            : (await sender.Send(new GetRuleProfilesQuery(new GetRuleProfilesInput(UserId)), ct)).Unwrap().FirstOrDefault(p => p.Id == ruleProfileId);
        var set = rules is null ? null : new Pottmayer.Pandora.Modules.Career.Domain.Values.RuleSet(rules.Name, rules.Language, rules.MaxPages,
            rules.MinAchievementsPerPosition, rules.MaxAchievementsPerPosition, rules.AchievementFormat, rules.RequireMetric, rules.HighlightTechnologyIds,
            rules.Instructions);
        return (await sender.Send(new RefineDocumentCommand(new RefineDocumentInput(UserId, content.GetRawText(), instruction, language, set)), ct)).Unwrap();
    }
}
