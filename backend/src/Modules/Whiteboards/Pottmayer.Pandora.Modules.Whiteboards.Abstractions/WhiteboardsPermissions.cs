using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Abstractions;

/// <summary>
/// Permission keys of the Whiteboards module (<c>whiteboards.resource.action</c>). The module declares them in its
/// <c>ApplicationDI</c>; requests and checks reference these constants instead of strings.
/// </summary>
public static class WhiteboardsPermissions
{
    /// <summary>Module segment of every key.</summary>
    public const string Module = WhiteboardsModule.Name;

    /// <summary>Boards and what is drawn on them.</summary>
    public static class Boards
    {
        public const string Resource = "boards";

        public const string Read = Module + "." + Resource + "." + PermissionActions.Read;
        public const string Create = Module + "." + Resource + "." + PermissionActions.Create;
        public const string Update = Module + "." + Resource + "." + PermissionActions.Update;
        public const string Delete = Module + "." + Resource + "." + PermissionActions.Delete;
    }

    /// <summary>The templates a user saved from their boards.</summary>
    public static class Templates
    {
        public const string Resource = "templates";

        public const string Read = Module + "." + Resource + "." + PermissionActions.Read;
        public const string Create = Module + "." + Resource + "." + PermissionActions.Create;
        public const string Update = Module + "." + Resource + "." + PermissionActions.Update;
        public const string Delete = Module + "." + Resource + "." + PermissionActions.Delete;
    }

    /// <summary>The packs of icons, shapes and templates a user may add items from.</summary>
    public static class Packs
    {
        public const string Resource = "packs";

        public const string Read = Module + "." + Resource + "." + PermissionActions.Read;
    }
}
