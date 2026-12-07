namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="Kind">related, blocks, duplicates or predecessor (or blocked-by, duplicated-by, successor), read from the item.</param>
/// <param name="TargetKey">Another item of the same project, such as PAN-7.</param>
public sealed record AddLinkRequest(string Kind, string TargetKey);
