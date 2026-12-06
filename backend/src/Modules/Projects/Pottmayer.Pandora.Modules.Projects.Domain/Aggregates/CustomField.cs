using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Ddd;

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
}
