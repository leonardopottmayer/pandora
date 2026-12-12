using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SetBoardPicture;

/// <param name="Version">The document version the picture shows.</param>
/// <param name="X">The board area it covers, in board units (likewise Y, W, H).</param>
public sealed record SetBoardPictureInput(Guid UserId, Guid BoardId, byte[] Content, int Version, double X, double Y, double W, double H);

/// <summary>Keeps the picture the web took of a board: the board list's thumbnail, and what an agent sees.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class SetBoardPictureCommand(SetBoardPictureInput input) : CommandBase<SetBoardPictureInput, bool>(input);
