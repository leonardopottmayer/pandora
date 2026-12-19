using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateImport;

public sealed class CreateImportCommandHandler(IUnitOfWorkFactory factory, ILibrary library, TimeProvider timeProvider)
    : CommandHandlerBase<CreateImportCommand, ImportDto>
{
    protected override async Task<Result<ImportDto>> HandleAsync(CreateImportCommand request, CancellationToken ct)
    {
        var input = request.Input;
        Result<Import> import;
        if (input.Text is not null)
        {
            import = Import.FromText(input.UserId, input.Origin, input.Text, timeProvider);
        }
        else
        {
            var fileId = input.LibraryFileId;
            if (input.Upload is { } upload)
            {
                if (!IsImageOrPdf(upload.ContentType)) return Fail([CareerErrors.ImportUnsupportedFile]);
                var added = await library.AddAsync(input.UserId, LibraryModules.Career, upload.FileName, upload.ContentType, upload.Content, ct);
                if (!added.IsSuccess) return Fail([CareerErrors.InvalidImport]);
                fileId = added.File!.Id;
            }
            else if (fileId is { } id)
            {
                var file = await library.GetAsync(input.UserId, id, ct);
                if (file is null) return Fail([CareerErrors.ImportFileNotFound]);
                if (!IsImageOrPdf(file.ContentType)) return Fail([CareerErrors.ImportUnsupportedFile]);
            }
            if (fileId is null) return Fail([CareerErrors.InvalidImport]);
            import = Import.FromFile(input.UserId, input.Origin, fileId.Value, timeProvider);
        }
        if (import.IsFailure) return Fail([.. import.Errors]);

        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            await ctx.AcquireRepository<IImportRepository>().AddAsync(import.Value!, token);
            return Ok(ImportDto.From(import.Value!));
        }, cancellationToken: ct);
    }

    internal static bool IsImageOrPdf(string contentType) =>
        contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
        || contentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase);
}
