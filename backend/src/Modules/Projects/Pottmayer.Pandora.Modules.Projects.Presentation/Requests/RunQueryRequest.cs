using Pottmayer.Pandora.Modules.Projects.Domain.Querying;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="Query">The query as a tree; give it or <paramref name="Text"/>, not both.</param>
public sealed record RunQueryRequest(Query? Query, string? Text);
