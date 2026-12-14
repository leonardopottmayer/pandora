using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.GenerateCards;

/// <param name="PageId">A page covered by one of the topic's sources.</param>
/// <param name="Kinds">The card kinds wanted.</param>
/// <param name="PerPage">About how many cards, 1 to 20.</param>
public sealed record GenerateCardsInput(Guid UserId, Guid TopicId, Guid PageId, IReadOnlyList<string> Kinds, int PerPage);

/// <summary>
/// Asks the Assistant for cards from one page and keeps the valid, new ones as drafts. The page counts as
/// seen at the version read. A provider failure creates nothing for the page.
/// </summary>
[RequiresPermission(StudyPermissions.Cards.Create)]
public sealed class GenerateCardsCommand(GenerateCardsInput input) : CommandBase<GenerateCardsInput, GenerateCardsDto>(input);
