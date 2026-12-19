using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetLogEntries;

public sealed record GetLogEntriesInput(Guid UserId, DateOnly? From = null, DateOnly? To = null, Guid? ProjectId = null, string? Kind = null);

/// <summary>The user's log entries, newest first, filtered by period, project and kind.</summary>
[RequiresPermission(CareerPermissions.Log.Read)]
public sealed class GetLogEntriesQuery(GetLogEntriesInput input) : QueryBase<GetLogEntriesInput, IReadOnlyList<LogEntryDto>>(input);
