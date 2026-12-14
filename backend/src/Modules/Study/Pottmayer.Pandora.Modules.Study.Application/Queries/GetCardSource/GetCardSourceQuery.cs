using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Queries.GetCardSource;

public sealed record GetCardSourceInput(Guid UserId, Guid CardId);

/// <summary>The card's source excerpt (spec §8.3): its blocks' text, or none when the card names no blocks.</summary>
[RequiresPermission(StudyPermissions.Cards.Read)]
public sealed class GetCardSourceQuery(GetCardSourceInput input) : QueryBase<GetCardSourceInput, CardSourceDto>(input);
