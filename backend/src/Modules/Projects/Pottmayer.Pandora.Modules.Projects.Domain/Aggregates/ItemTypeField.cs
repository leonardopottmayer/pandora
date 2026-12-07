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

    /// <param name="defaultValue">JSON already checked against the field (<c>FieldRules.TryNormalize</c>); null for none.</param>
    public static ItemTypeField Create(Guid itemTypeId, Guid fieldId, bool isRequired, string? defaultValue, int position) =>
        new() { ItemTypeId = itemTypeId, FieldId = fieldId, IsRequired = isRequired, DefaultValue = defaultValue, Position = position };
}
