using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Queries.GetToday;

public sealed record GetTodayInput(Guid UserId, Guid? TopicId);

/// <summary>Today's session (spec §8.1): overdue first, then due, then new, topics interleaved, within the daily limits.</summary>
[RequiresPermission(StudyPermissions.Reviews.Read)]
public sealed class GetTodayQuery(GetTodayInput input) : QueryBase<GetTodayInput, TodayDto>(input);
