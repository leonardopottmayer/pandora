using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetDrafts;

/// <param name="ImportId">Every draft of this import, whatever its status; all pending drafts when null.</param>
public sealed record GetDraftsInput(Guid UserId, Guid? ImportId);

/// <summary>The inbox: drafts waiting for the user, oldest first.</summary>
[RequiresPermission(CareerPermissions.Inbox.Read)]
public sealed class GetDraftsQuery(GetDraftsInput input) : QueryBase<GetDraftsInput, IReadOnlyList<DraftDto>>(input);
