namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <param name="Field">The field id, such as <c>remainingWork</c> or <c>custom:{fieldId}</c>.</param>
/// <param name="Label">A system field's English label, or a custom field's name.</param>
public sealed record QueryColumnDto(string Field, string Label);
