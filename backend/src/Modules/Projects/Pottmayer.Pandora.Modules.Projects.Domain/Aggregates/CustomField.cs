using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Fields;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>
/// A custom field of a project (prj007). Its values live in each item's <c>custom</c> document, keyed by the field's
/// id. <see cref="Config"/> is a JSON object whose shape depends on <see cref="Type"/>.
/// </summary>
public sealed class CustomField : AggregateRoot<Guid>
{
    public const int NameMaxLength = 60;

    public Guid ProjectId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public FieldType Type { get; private set; } = FieldType.Text;
    public string Config { get; private set; } = "{}";
    public int Position { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private CustomField() { }

    public static Result<CustomField> Create(
        Guid projectId, string name, FieldType type, JsonElement config, int position, TimeProvider timeProvider)
    {
        var field = new CustomField
        {
            Id = Guid.CreateVersion7(), ProjectId = projectId, Type = type, Position = position, CreatedAt = timeProvider.GetUtcNow(),
        };
        if ((field.Rename(name) ?? field.SetConfig(config)) is { } error) return Result<CustomField>.Failure([error]);
        return Result<CustomField>.Success(field);
    }

    public Error? Rename(string? name)
    {
        if (CleanName(name) is not { } clean) return FieldErrors.InvalidName;
        Name = clean;
        return null;
    }

    /// <summary>Replaces the settings; the type never changes, so they are checked against it.</summary>
    public Error? SetConfig(JsonElement config)
    {
        if (FieldRules.NormalizeConfig(Type, config) is not { } normalized) return FieldErrors.InvalidConfig;
        Config = normalized;
        return null;
    }

    public void MoveTo(int position) => Position = position;

    /// <summary>The name as stored, or null when it is empty or longer than <see cref="NameMaxLength"/>.</summary>
    public static string? CleanName(string? name) =>
        name?.Trim() is { Length: > 0 and <= NameMaxLength } trimmed ? trimmed : null;
}
