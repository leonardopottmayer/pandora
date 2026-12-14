using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Queries.GetTopics;

public sealed record GetTopicsInput(Guid UserId);

/// <summary>Every topic, archived ones included, with its active, due and new card counts.</summary>
[RequiresPermission(StudyPermissions.Topics.Read)]
public sealed class GetTopicsQuery(GetTopicsInput input) : QueryBase<GetTopicsInput, IReadOnlyList<TopicDto>>(input);
