using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Goals.Application.Queries.GetEntries;

public sealed record GetEntriesInput(Guid UserId, DateOnly From, DateOnly To, Guid? GoalId);

/// <summary>The user's entries in a date range (at most about two years), optionally of one goal.</summary>
[RequiresPermission(GoalsPermissions.Entries.Read)]
public sealed class GetEntriesQuery(GetEntriesInput input) : QueryBase<GetEntriesInput, IReadOnlyList<GoalEntryDto>>(input);
