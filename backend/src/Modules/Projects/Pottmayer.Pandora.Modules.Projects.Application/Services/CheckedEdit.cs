using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>An edit that passed every check (<see cref="ItemEditor.CheckAsync"/>), with what the checks resolved.</summary>
public sealed record CheckedEdit(WorkItem Item, ItemEdit Edit, WorkflowState State, string? Reason, string Custom);
