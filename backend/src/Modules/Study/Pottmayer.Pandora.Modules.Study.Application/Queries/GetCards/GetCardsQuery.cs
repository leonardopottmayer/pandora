using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Queries.GetCards;

public sealed record GetCardsInput(Guid UserId, Guid TopicId);

/// <summary>Every card of a topic, any status, with its schedule under the topic's method.</summary>
[RequiresPermission(StudyPermissions.Cards.Read)]
public sealed class GetCardsQuery(GetCardsInput input) : QueryBase<GetCardsInput, IReadOnlyList<CardDto>>(input);
