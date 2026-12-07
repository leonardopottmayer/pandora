namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A member of a project; names come with member management.</summary>
public sealed record MemberDto(Guid UserId, string Role, bool IsMe);
