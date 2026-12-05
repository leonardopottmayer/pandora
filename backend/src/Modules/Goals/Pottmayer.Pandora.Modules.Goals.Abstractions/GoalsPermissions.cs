using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Goals.Abstractions;

/// <summary>
/// Permission keys of the Goals module (<c>goals.resource.action</c>). The module declares them in its
/// <c>ApplicationDI</c>; requests and checks reference these constants instead of strings.
/// </summary>
public static class GoalsPermissions
{
    /// <summary>Module segment of every key.</summary>
    public const string Module = GoalsModule.Name;

    public static class Goals
    {
        public const string Resource = "goals";

        public const string Read = Module + "." + Resource + "." + PermissionActions.Read;
        public const string Create = Module + "." + Resource + "." + PermissionActions.Create;
        public const string Update = Module + "." + Resource + "." + PermissionActions.Update;
        public const string Delete = Module + "." + Resource + "." + PermissionActions.Delete;
    }

    public static class Entries
    {
        public const string Resource = "entries";

        public const string Read = Module + "." + Resource + "." + PermissionActions.Read;
        public const string Create = Module + "." + Resource + "." + PermissionActions.Create;
        public const string Delete = Module + "." + Resource + "." + PermissionActions.Delete;
    }
}
