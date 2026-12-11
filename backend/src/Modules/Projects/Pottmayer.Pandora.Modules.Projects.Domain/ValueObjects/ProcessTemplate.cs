using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

/// <summary>The process a project is created from; the project gets its own copy.</summary>
public sealed record ProcessTemplate : IDomainValue<ProcessTemplate>
{
    public string Value { get; }

    private ProcessTemplate(string value) => Value = value;

    public static readonly ProcessTemplate Basic = new("basic");
    public static readonly ProcessTemplate Agile = new("agile");
    public static readonly ProcessTemplate Scrum = new("scrum");

    public static readonly IReadOnlyList<ProcessTemplate> All = [Basic, Agile, Scrum];

    public static bool IsSupported(string? value) => All.Any(x => x.Value == value);

    public static ProcessTemplate FromValue(string value) =>
        All.FirstOrDefault(x => x.Value == value)
        ?? throw new ArgumentException($"Unsupported ProcessTemplate value: '{value}'.", nameof(value));

    public override string ToString() => Value;
}
