using Pottmayer.Pandora.Modules.Projects.Domain.Querying;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <summary>Creates or replaces a saved query.</summary>
public sealed record SaveQueryRequest(string Name, Query? Query, bool IsShared);
