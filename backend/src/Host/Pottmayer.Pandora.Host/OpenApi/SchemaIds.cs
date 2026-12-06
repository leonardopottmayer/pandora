using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.OpenApi;

namespace Pottmayer.Pandora.Host.OpenApi;

/// <summary>
/// Schema ids: the generator names a schema after its type, so two modules' <c>TagDto</c> would share one
/// schema. A name that more than one module declares gets the module in front (<c>NotesTagDto</c>), also
/// inside generic ids (<c>HttpResponseOfIReadOnlyListOfNotesTagDto</c>).
/// </summary>
internal static class SchemaIds
{
    private const string ModulesNamespace = "Pottmayer.Pandora.Modules.";

    private static readonly Lazy<HashSet<string>> SharedNames = new(() => AppDomain.CurrentDomain.GetAssemblies()
        .Where(a => a.GetName().Name?.StartsWith(ModulesNamespace, StringComparison.Ordinal) == true)
        .SelectMany(a => a.GetExportedTypes())
        .GroupBy(t => t.Name)
        .Where(g => g.Select(ModuleOf).Distinct().Count() > 1)
        .Select(g => g.Key)
        .ToHashSet());

    public static string? Create(JsonTypeInfo info) =>
        OpenApiOptions.CreateDefaultSchemaReferenceId(info) is null ? null : Name(info.Type);

    private static string Name(Type type)
    {
        if (type.IsArray)
            return $"ArrayOf{Name(type.GetElementType()!)}";
        if (type.IsGenericType)
            return $"{type.Name[..type.Name.IndexOf('`')]}Of{string.Join("And", type.GetGenericArguments().Select(Name))}";
        return SharedNames.Value.Contains(type.Name) && ModuleOf(type) is { } module ? module + type.Name : type.Name;
    }

    private static string? ModuleOf(Type type) =>
        type.Namespace is { } ns && ns.StartsWith(ModulesNamespace, StringComparison.Ordinal)
            ? ns[ModulesNamespace.Length..].Split('.')[0]
            : null;
}
