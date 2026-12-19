using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

/// <summary>
/// Something AI proposed (an import or the Assistant) waiting in the inbox (car013). Approving it creates the
/// real row, merging fills an existing one; either way <see cref="ResultId"/> points at that row.
/// </summary>
public sealed class Draft : AggregateRoot<Guid>
{
    public const int RefMaxLength = 40;

    public Guid UserId { get; private set; }
    public string Kind { get; private set; } = string.Empty;
    /// <summary>The proposed fields as JSON; its shape depends on <see cref="Kind"/>.</summary>
    public string Payload { get; private set; } = "{}";
    /// <summary>Its key inside the import, which children use to point at it.</summary>
    public string? Ref { get; private set; }
    public Guid? ImportId { get; private set; }
    public string Origin { get; private set; } = string.Empty;
    /// <summary>An existing record that looks like the same thing.</summary>
    public Guid? MatchId { get; private set; }
    public string Status { get; private set; } = DraftStatuses.Pending;
    public Guid? ResultId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    public bool IsPending => Status == DraftStatuses.Pending;

    private Draft() { }

    public static Draft FromImport(Guid userId, Guid importId, string kind, string? @ref, string payload, Guid? matchId, TimeProvider time)
    {
        var draft = New(userId, kind, payload, time);
        (draft.ImportId, draft.Origin, draft.Ref, draft.MatchId) = (importId, DraftOrigins.Import, @ref, matchId);
        return draft;
    }

    public static Draft FromAssistant(Guid userId, string kind, string payload, TimeProvider time) =>
        New(userId, kind, payload, time);

    private static Draft New(Guid userId, string kind, string payload, TimeProvider time) =>
        DraftKinds.All.Contains(kind)
            ? new Draft
            {
                Id = Guid.CreateVersion7(), UserId = userId, Kind = kind, Payload = payload, Origin = DraftOrigins.Assistant,
                CreatedAt = time.GetUtcNow(),
            }
            : throw new ArgumentException($"Unknown draft kind '{kind}'.", nameof(kind));

    public Result UpdatePayload(string payload, TimeProvider time)
    {
        if (!IsPending) return Result.Failure([CareerErrors.DraftNotPending]);
        (Payload, UpdatedAt) = (payload, time.GetUtcNow());
        return Result.Success();
    }

    public Result Approve(Guid resultId, TimeProvider time) => Close(DraftStatuses.Approved, resultId, time);

    public Result Merge(Guid resultId, TimeProvider time) => Close(DraftStatuses.Merged, resultId, time);

    public Result Reject(TimeProvider time) => Close(DraftStatuses.Rejected, null, time);

    private Result Close(string status, Guid? resultId, TimeProvider time)
    {
        if (!IsPending) return Result.Failure([CareerErrors.DraftNotPending]);
        (Status, ResultId, UpdatedAt) = (status, resultId, time.GetUtcNow());
        return Result.Success();
    }
}
