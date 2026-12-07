namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

public sealed record BoardLaneDto(Guid Id, string Name, bool IsDefault, int Position);
