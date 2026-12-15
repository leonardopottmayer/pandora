using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Commands.AddTopicSource;
using Pottmayer.Pandora.Modules.Study.Application.Commands.CreateTopic;
using Pottmayer.Pandora.Modules.Study.Application.Commands.DeleteTopic;
using Pottmayer.Pandora.Modules.Study.Application.Commands.RemoveTopicSource;
using Pottmayer.Pandora.Modules.Study.Application.Commands.SetTopicArchived;
using Pottmayer.Pandora.Modules.Study.Application.Commands.UpdateSettings;
using Pottmayer.Pandora.Modules.Study.Application.Commands.SuggestTopics;
using Pottmayer.Pandora.Modules.Study.Application.Commands.WriteStarterPage;
using Pottmayer.Pandora.Modules.Study.Application.Commands.UpdateTopic;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetCatalog;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetSettings;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetTopics;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetTopicSources;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Study.Presentation.Mcp;

/// <summary>Study topics and their Notes sources, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class StudyTopicTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "study_get_catalog", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The review methods (schedulers), card kinds with their default grader, and graders available.")]
    [RequiresPermission(StudyPermissions.Topics.Read)]
    public async Task<CatalogDto> CatalogAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetCatalogQuery(new GetCatalogInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "study_list_topics", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's study topics, archived ones included, with active, due-today and new card counts.")]
    [RequiresPermission(StudyPermissions.Topics.Read)]
    public async Task<IReadOnlyList<TopicDto>> ListAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetTopicsQuery(new GetTopicsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "study_create_topic", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a study topic. It reviews with FSRS unless another scheduler key is given.")]
    [RequiresPermission(StudyPermissions.Topics.Create)]
    public async Task<TopicDto> CreateAsync(
        string name, string? description = null, string? icon = null, string? color = null,
        [Description("New cards a day; default from the settings (10).")] int? newCardsPerDay = null,
        [Description("Reviews a day; default from the settings (100).")] int? reviewsPerDay = null,
        string? schedulerKey = null,
        [Description("The topic it goes under, from study_list_topics; omit for a top-level topic.")] Guid? parentId = null,
        CancellationToken ct = default) =>
        (await sender.Send(new CreateTopicCommand(new CreateTopicInput(
            UserId, name, description, icon, color, newCardsPerDay, reviewsPerDay, schedulerKey, parentId)), ct)).Unwrap();

    [McpServerTool(Name = "study_update_topic", OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a topic's settings, its place in the tree included (omitting parentId moves it to the top). A different scheduler key rebuilds every card's schedule from its review log.")]
    [RequiresPermission(StudyPermissions.Topics.Update)]
    public async Task<TopicDto> UpdateAsync(
        Guid topicId, string name, int newCardsPerDay, int reviewsPerDay, string schedulerKey,
        string? description = null, string? icon = null, string? color = null, Guid? parentId = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateTopicCommand(new UpdateTopicInput(
            UserId, topicId, name, description, icon, color, newCardsPerDay, reviewsPerDay, schedulerKey, parentId)), ct)).Unwrap();

    [McpServerTool(Name = "study_suggest_topics", OpenWorld = false, UseStructuredContent = true)]
    [Description("Asks the Assistant for 3 to 5 topics to study next, from the user's topic tree and progress. Creates nothing: show them, and create the ones the user picks with study_create_topic.")]
    [RequiresPermission(StudyPermissions.Topics.Create)]
    public async Task<IReadOnlyList<TopicSuggestionDto>> SuggestAsync(
        [Description("Suggest subtopics of this topic; omit to suggest from the whole tree.")] Guid? parentId = null, CancellationToken ct = default) =>
        (await sender.Send(new SuggestTopicsCommand(new SuggestTopicsInput(UserId, parentId)), ct)).Unwrap();

    [McpServerTool(Name = "study_write_starter_page", OpenWorld = false, UseStructuredContent = true)]
    [Description("Has the Assistant write a first draft page for a topic, creates it in Notes and adds it to the topic's sources. The user corrects it in Notes afterwards.")]
    [RequiresPermission(StudyPermissions.Topics.Update)]
    public async Task<TopicSourceDto> WriteStarterPageAsync(
        Guid topicId, [Description("The Notes folder for the page (notes_list_folders); omit for the default space.")] Guid? folderId = null,
        CancellationToken ct = default) =>
        (await sender.Send(new WriteStarterPageCommand(new WriteStarterPageInput(UserId, topicId, folderId)), ct)).Unwrap();

    [McpServerTool(Name = "study_get_settings", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The user's Study settings: the daily reminder (on/off and local time) and the daily limits a new topic starts with.")]
    [RequiresPermission(StudyPermissions.Topics.Read)]
    public async Task<StudySettingsDto> GetSettingsAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetSettingsQuery(new GetSettingsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "study_update_settings", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces the Study settings. The reminder goes out once a day at the time given, through the user's channels, only when cards are due.")]
    [RequiresPermission(StudyPermissions.Topics.Update)]
    public async Task<StudySettingsDto> UpdateSettingsAsync(
        bool reminderEnabled,
        [Description("Local time in the user's time zone, HH:mm.")] string reminderTime,
        [Description("New cards a day for topics created from now on.")] int defaultNewCardsPerDay,
        [Description("Reviews a day for topics created from now on.")] int defaultReviewsPerDay,
        CancellationToken ct = default) =>
        (await sender.Send(new UpdateSettingsCommand(new UpdateSettingsInput(
            UserId, reminderEnabled, reminderTime, defaultNewCardsPerDay, defaultReviewsPerDay)), ct)).Unwrap();

    [McpServerTool(Name = "study_archive_topic", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Archives a topic (it leaves Today, its cards are kept) or, with archived false, brings it back.")]
    [RequiresPermission(StudyPermissions.Topics.Update)]
    public async Task<TopicDto> ArchiveAsync(Guid topicId, bool archived = true, CancellationToken ct = default) =>
        (await sender.Send(new SetTopicArchivedCommand(new SetTopicArchivedInput(UserId, topicId, archived)), ct)).Unwrap();

    [McpServerTool(Name = "study_delete_topic", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a topic with its cards and review history. The Notes pages are not touched.")]
    [RequiresPermission(StudyPermissions.Topics.Delete)]
    public async Task<bool> DeleteAsync(Guid topicId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteTopicCommand(new DeleteTopicInput(UserId, topicId)), ct)).Unwrap();

    [McpServerTool(Name = "study_list_sources", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists a topic's Notes sources with the pages each covers now; unavailable ones are gone or unreadable.")]
    [RequiresPermission(StudyPermissions.Topics.Read)]
    public async Task<IReadOnlyList<TopicSourceDto>> ListSourcesAsync(Guid topicId, CancellationToken ct = default) =>
        (await sender.Send(new GetTopicSourcesQuery(new GetTopicSourcesInput(UserId, topicId)), ct)).Unwrap();

    [McpServerTool(Name = "study_add_source", OpenWorld = false, UseStructuredContent = true)]
    [Description("Links a Notes folder or page to a topic. Ids come from notes_list_folders and notes_list_pages.")]
    [RequiresPermission(StudyPermissions.Topics.Update)]
    public async Task<TopicSourceDto> AddSourceAsync(
        Guid topicId,
        [Description("folder or page.")] string kind,
        [Description("The Notes folder id or page id.")] Guid notesId,
        [Description("A folder's subfolders, or a page's sub-pages.")] bool includeChildren = false,
        CancellationToken ct = default) =>
        (await sender.Send(new AddTopicSourceCommand(new AddTopicSourceInput(UserId, topicId, kind, notesId, includeChildren)), ct)).Unwrap();

    [McpServerTool(Name = "study_remove_source", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Unlinks a source from a topic. Cards made from its pages stay.")]
    [RequiresPermission(StudyPermissions.Topics.Update)]
    public async Task<bool> RemoveSourceAsync(Guid topicId, Guid sourceId, CancellationToken ct = default) =>
        (await sender.Send(new RemoveTopicSourceCommand(new RemoveTopicSourceInput(UserId, topicId, sourceId)), ct)).Unwrap();
}
