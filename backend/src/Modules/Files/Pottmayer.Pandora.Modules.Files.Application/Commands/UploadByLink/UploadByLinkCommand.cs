using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Files.Application.Commands.UploadByLink;

public sealed record UploadByLinkInput(string Token, string? FileName, string? ContentType, byte[] Content);

/// <summary>
/// Adds a file to the library through a one-time upload link. No signed-in user: the link is the
/// authorization (the permission was checked when it was issued), and it is spent by this call.
/// </summary>
public sealed class UploadByLinkCommand(UploadByLinkInput input)
    : CommandBase<UploadByLinkInput, LibraryFileDto>(input);
