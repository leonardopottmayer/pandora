using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

/// <summary>The fixed category every workflow state belongs to; reports and "open items" read it, so they work with any workflow.</summary>
public sealed record StateCategory : IDomainValue<StateCategory>
{
    public string Value { get; }

    private StateCategory(string value) => Value = value;

    public static readonly StateCategory Proposed = new("proposed");
    public static readonly StateCategory InProgress = new("in-progress");
    public static readonly StateCategory Resolved = new("resolved");
    public static readonly StateCategory Completed = new("completed");
    public static readonly StateCategory Removed = new("removed");

    public static readonly IReadOnlyList<StateCategory> All = [Proposed, InProgress, Resolved, Completed, Removed];

    public static bool IsSupported(string? value) => All.Any(x => x.Value == value);

    public static StateCategory FromValue(string value) =>
        All.FirstOrDefault(x => x.Value == value)
        ?? throw new ArgumentException($"Unsupported StateCategory value: '{value}'.", nameof(value));

    public override string ToString() => Value;
}
