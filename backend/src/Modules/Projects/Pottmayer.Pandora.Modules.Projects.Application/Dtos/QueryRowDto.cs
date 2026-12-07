namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>An item in a query's results.</summary>
/// <param name="Matched">False for an ancestor shown only to complete the tree (tree mode).</param>
/// <param name="Values">
/// Each column's value by field id: a number for number fields, else text (type and state names, the iteration's path,
/// dates as yyyy-MM-dd, the assignee's user id, tags joined by ", "); null when empty.
/// </param>
public sealed record QueryRowDto(Guid Id, string Key, Guid? ParentId, bool Matched, IReadOnlyDictionary<string, object?> Values);
