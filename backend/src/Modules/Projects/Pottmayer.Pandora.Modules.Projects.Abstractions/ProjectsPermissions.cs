using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Abstractions;

/// <summary>
/// Permission keys of the Projects module (<c>projects.resource.action</c>). They say what a user may do in the
/// module at all; inside a project, the user's role in it decides.
/// </summary>
public static class ProjectsPermissions
{
    /// <summary>Module segment of every key.</summary>
    public const string Module = ProjectsModule.Name;

    /// <summary>Projects and their settings.</summary>
    public static class Projects
    {
        public const string Resource = "projects";

        public const string Read = Module + "." + Resource + "." + PermissionActions.Read;
        public const string Create = Module + "." + Resource + "." + PermissionActions.Create;
        public const string Update = Module + "." + Resource + "." + PermissionActions.Update;
        public const string Delete = Module + "." + Resource + "." + PermissionActions.Delete;
    }

    /// <summary>Work items, their comments and attachments.</summary>
    public static class Items
    {
        public const string Resource = "items";

        public const string Read = Module + "." + Resource + "." + PermissionActions.Read;
        public const string Create = Module + "." + Resource + "." + PermissionActions.Create;
        public const string Update = Module + "." + Resource + "." + PermissionActions.Update;
        public const string Delete = Module + "." + Resource + "." + PermissionActions.Delete;
    }
}
