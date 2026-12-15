using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;

namespace Pottmayer.Pandora.Modules.Identity.Application.Queries.Passkeys.GetPasskeys;

public sealed record GetPasskeysInput(Guid UserId);

public sealed class GetPasskeysQuery(GetPasskeysInput input)
    : QueryBase<GetPasskeysInput, IReadOnlyList<PasskeyDto>>(input);
