namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A link of an item, read from that item's side.</summary>
/// <param name="Kind">The stored kind: related, blocks, duplicates or predecessor.</param>
/// <param name="Direction">outgoing when the item is the link's source, incoming otherwise.</param>
/// <param name="Label">How the link reads from the item, such as <c>blocks</c> or <c>blocked by</c>.</param>
public sealed record ItemLinkDto(string Kind, string Direction, string Label, LinkedItemDto Item);
