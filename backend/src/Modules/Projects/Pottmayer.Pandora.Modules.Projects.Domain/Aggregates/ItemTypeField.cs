namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>
/// A custom field on an item type (prj008): whether the type requires it, the value a new item starts with (JSON, in
/// the field's value shape) and its place on the type's form.
/// </summary>
public sealed class ItemTypeField
{
    public Guid ItemTypeId { get; private set; }
    public Guid FieldId { get; private set; }
    public bool IsRequired { get; private set; }
    public string? DefaultValue { get; private set; }
    public int Position { get; private set; }

    private ItemTypeField() { }
}
