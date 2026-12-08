namespace Pottmayer.Pandora.Modules.Whiteboards.Abstractions;

/// <summary>
/// Cross-cutting identity of the Whiteboards module, shared across its layers.
/// </summary>
public static class WhiteboardsModule
{
    /// <summary>Logical name of the module. Also used as the database routing key.</summary>
    public const string Name = "whiteboards";

    /// <summary>Database pipeline key (Tars) for this module.</summary>
    public const string DatabaseKey = Name;

    /// <summary>Database schema that owns this module's tables.</summary>
    public const string Schema = Name;
}
