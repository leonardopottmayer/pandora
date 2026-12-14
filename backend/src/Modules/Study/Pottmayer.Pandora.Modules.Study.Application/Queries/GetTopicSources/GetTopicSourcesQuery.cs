using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Queries.GetTopicSources;

public sealed record GetTopicSourcesInput(Guid UserId, Guid TopicId);

/// <summary>The topic's sources with the Notes pages each covers right now.</summary>
[RequiresPermission(StudyPermissions.Topics.Read)]
public sealed class GetTopicSourcesQuery(GetTopicSourcesInput input) : QueryBase<GetTopicSourcesInput, IReadOnlyList<TopicSourceDto>>(input);
