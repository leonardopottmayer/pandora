using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateImport;

/// <summary>A file sent from the import screen, stored in the library's Career folder before it is read.</summary>
public sealed record ImportUpload(string FileName, string ContentType, byte[] Content);

/// <summary>Exactly one of <paramref name="Text"/>, <paramref name="LibraryFileId"/> and <paramref name="Upload"/>.</summary>
public sealed record CreateImportInput(Guid UserId, string Origin, string? Text, Guid? LibraryFileId, ImportUpload? Upload);

/// <summary>Queues a resume file or a profile text for the import job to read with AI into drafts (spec §7.2).</summary>
[RequiresPermission(CareerPermissions.Imports.Create)]
public sealed class CreateImportCommand(CreateImportInput input) : CommandBase<CreateImportInput, ImportDto>(input);
