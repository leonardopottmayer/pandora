using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

/// <summary>A member's role in a project: admin (everything), member (items, comments), reader (read only).</summary>
public sealed record ProjectRole : IDomainValue<ProjectRole>
{
    public string Value { get; }

    private ProjectRole(string value) => Value = value;

    public static readonly ProjectRole Reader = new("reader");
    public static readonly ProjectRole Member = new("member");
    public static readonly ProjectRole Admin = new("admin");

    public static readonly IReadOnlyList<ProjectRole> All = [Reader, Member, Admin];

    public static bool IsSupported(string? value) => All.Any(x => x.Value == value);

    public static ProjectRole FromValue(string value) =>
        All.FirstOrDefault(x => x.Value == value)
        ?? throw new ArgumentException($"Unsupported ProjectRole value: '{value}'.", nameof(value));

    /// <summary>Whether this role includes <paramref name="required"/> (reader &lt; member &lt; admin).</summary>
    public bool Includes(ProjectRole required) => Rank(this) >= Rank(required);

    private static int Rank(ProjectRole role) => role == Admin ? 3 : role == Member ? 2 : 1;

    public override string ToString() => Value;
}
