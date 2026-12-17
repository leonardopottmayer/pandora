using Pottmayer.Pandora.Modules.Admin.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;

namespace Pottmayer.Pandora.Modules.Admin.Application.Queries.EvaluateFlags;

public sealed record EvaluateFlagsInput(Guid UserId);

/// <summary>
/// Every declared flag evaluated through OpenFeature for the signed-in user, for the web client's
/// OFREP provider. Any signed-in user may read them: hiding is comfort, each request is still checked.
/// </summary>
public sealed class EvaluateFlagsQuery(EvaluateFlagsInput input)
    : QueryBase<EvaluateFlagsInput, IReadOnlyList<FlagEvaluationDto>>(input);
