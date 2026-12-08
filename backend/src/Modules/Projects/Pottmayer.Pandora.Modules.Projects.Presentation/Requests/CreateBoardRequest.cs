namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

public sealed record CreateBoardRequest(Guid BacklogLevelId, string Name);
