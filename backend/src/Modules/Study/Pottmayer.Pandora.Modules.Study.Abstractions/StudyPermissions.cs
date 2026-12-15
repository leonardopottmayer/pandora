using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Abstractions;

/// <summary>
/// Permission keys of the Study module (<c>study.resource.action</c>). The module declares them in its
/// <c>ApplicationDI</c>; requests and checks reference these constants instead of strings.
/// </summary>
public static class StudyPermissions
{
    /// <summary>Module segment of every key.</summary>
    public const string Module = StudyModule.Name;

    public static class Topics
    {
        public const string Resource = "topics";

        public const string Read = Module + "." + Resource + "." + PermissionActions.Read;
        public const string Create = Module + "." + Resource + "." + PermissionActions.Create;
        public const string Update = Module + "." + Resource + "." + PermissionActions.Update;
        public const string Delete = Module + "." + Resource + "." + PermissionActions.Delete;
    }

    public static class Cards
    {
        public const string Resource = "cards";

        public const string Read = Module + "." + Resource + "." + PermissionActions.Read;
        public const string Create = Module + "." + Resource + "." + PermissionActions.Create;
        public const string Update = Module + "." + Resource + "." + PermissionActions.Update;
        public const string Delete = Module + "." + Resource + "." + PermissionActions.Delete;
    }

    public static class Reviews
    {
        public const string Resource = "reviews";

        public const string Read = Module + "." + Resource + "." + PermissionActions.Read;
        public const string Create = Module + "." + Resource + "." + PermissionActions.Create;
    }
}
