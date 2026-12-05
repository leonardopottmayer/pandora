namespace Pottmayer.Pandora.Modules.Goals.Application.Dtos;

public sealed record GoalTargetDto(DateOnly StartsOn, decimal Target, decimal? TargetMax);
