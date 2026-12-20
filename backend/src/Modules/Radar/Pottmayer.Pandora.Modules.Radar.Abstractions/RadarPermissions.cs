using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Radar.Abstractions;

/// <summary>
/// Permission keys of the Radar module (<c>radar.resource.action</c>). The module declares them in its
/// <c>ApplicationDI</c>; requests and checks reference these constants instead of strings.
/// </summary>
public static class RadarPermissions
{
    /// <summary>Module segment of every key.</summary>
    public const string Module = RadarModule.Name;

    public static class Radars
    {
        public const string Resource = "radars";

        public const string Read = Module + "." + Resource + "." + PermissionActions.Read;
        public const string Create = Module + "." + Resource + "." + PermissionActions.Create;
        public const string Update = Module + "." + Resource + "." + PermissionActions.Update;
        public const string Delete = Module + "." + Resource + "." + PermissionActions.Delete;
    }

    /// <summary>Followed sources and search topics.</summary>
    public static class Sources
    {
        public const string Resource = "sources";

        public const string Read = Module + "." + Resource + "." + PermissionActions.Read;
        public const string Create = Module + "." + Resource + "." + PermissionActions.Create;
        public const string Update = Module + "." + Resource + "." + PermissionActions.Update;
        public const string Delete = Module + "." + Resource + "." + PermissionActions.Delete;
    }

    /// <summary>The feed: reading it, and feedback, saved and read marks.</summary>
    public static class Items
    {
        public const string Resource = "items";

        public const string Read = Module + "." + Resource + "." + PermissionActions.Read;
        public const string Update = Module + "." + Resource + "." + PermissionActions.Update;
    }
}
