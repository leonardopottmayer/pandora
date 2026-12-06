using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

/// <summary>Where a backlog level sits: portfolio levels (any number), the requirement level, the task level.</summary>
public sealed record LevelKind : IDomainValue<LevelKind>
{
    public string Value { get; }

    private LevelKind(string value) => Value = value;

    public static readonly LevelKind Portfolio = new("portfolio");
    public static readonly LevelKind Requirement = new("requirement");
    public static readonly LevelKind Task = new("task");

    public static readonly IReadOnlyList<LevelKind> All = [Portfolio, Requirement, Task];

    public static bool IsSupported(string? value) => All.Any(x => x.Value == value);

    public static LevelKind FromValue(string value) =>
        All.FirstOrDefault(x => x.Value == value)
        ?? throw new ArgumentException($"Unsupported LevelKind value: '{value}'.", nameof(value));

    public override string ToString() => Value;
}
