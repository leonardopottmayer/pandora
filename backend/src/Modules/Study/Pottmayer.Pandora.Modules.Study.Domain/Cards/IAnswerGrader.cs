using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Study.Domain.Scheduling;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Study.Domain.Cards;

/// <summary>Suggests a rating for an answer (spec §4.3), registered under its key. The user's rating is the one that counts.</summary>
public interface IAnswerGrader
{
    string Key { get; }

    Task<Result<GradeSuggestion>> GradeAsync(GradeRequest request, CancellationToken ct = default);
}

public sealed record GradeRequest(Guid UserId, string CardKind, JsonObject Content, string? Answer);

/// <param name="Rating">Null when the grader has no opinion and the user rates on their own.</param>
public sealed record GradeSuggestion(Rating? Rating, string? Feedback)
{
    public static readonly GradeSuggestion None = new(null, null);
}
