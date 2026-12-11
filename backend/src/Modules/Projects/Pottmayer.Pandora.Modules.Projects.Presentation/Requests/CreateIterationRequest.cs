namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="ParentId">Null adds the iteration at the top.</param>
/// <param name="StartDate">With an end date, makes it a sprint.</param>
public sealed record CreateIterationRequest(Guid? ParentId, string Name, DateOnly? StartDate, DateOnly? EndDate, string? Goal);
