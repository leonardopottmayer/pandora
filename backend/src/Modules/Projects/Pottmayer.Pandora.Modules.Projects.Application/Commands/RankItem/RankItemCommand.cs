using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.RankItem;

/// <param name="AfterKey">The item to go right after (PAN-3); give it, <paramref name="BeforeKey"/>, or both.</param>
/// <param name="BeforeKey">The item to go right before.</param>
public sealed record RankItemInput(Guid UserId, string ItemKey, string? AfterKey, string? BeforeKey);

/// <summary>
/// Puts an item between neighbours of its project by giving it a new rank. Ordering is not a field change: no
/// version, no history.
/// </summary>
[RequiresPermission(ProjectsPermissions.Items.Update)]
public sealed class RankItemCommand(RankItemInput input) : CommandBase<RankItemInput, RankDto>(input);
