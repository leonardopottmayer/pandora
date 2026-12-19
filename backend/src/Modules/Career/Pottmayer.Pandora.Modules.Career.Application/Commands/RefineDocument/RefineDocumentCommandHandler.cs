using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Documents;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Career.Domain.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.RefineDocument;

public sealed class RefineDocumentCommandHandler(IUnitOfWorkFactory factory, ITextCompletion textCompletion)
    : CommandHandlerBase<RefineDocumentCommand, GeneratedDocumentDto>
{
    protected override async Task<Result<GeneratedDocumentDto>> HandleAsync(RefineDocumentCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var instruction = Text.Optional(input.Instruction);
        if (instruction is null || instruction.Length > DocumentWriting.InstructionsMaxLength || DocumentContent.Parse(input.Content) is not { } current)
            return Fail([CareerErrors.InvalidRefine]);
        if (!AchievementLanguages.All.Contains(input.Language)) return Fail([CareerErrors.InvalidDocument]);

        // Only the ids and names needed to keep the answer honest; the AI sees the resume itself, nothing else.
        var (achievements, positions, credentials, technologies) = await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
            (await ctx.AcquireRepository<IAchievementRepository>().ListForUserAsync(input.UserId, token),
             await ctx.AcquireRepository<IPositionRepository>().ListForUserAsync(input.UserId, token),
             await ctx.AcquireRepository<ICredentialRepository>().ListForUserAsync(input.UserId, token),
             await ctx.AcquireRepository<ITechnologyRepository>().ListForUserAsync(input.UserId, token)), cancellationToken: ct);

        var answer = await textCompletion.CompleteAsync(input.UserId, DocumentWriting.RefineInstruction(input.Language, input.Rules),
            $"Resume:\n{current.ToJson()}\n\nRequest: {instruction}", ct);
        if (answer.IsFailure) return Fail([.. answer.Errors]);

        var known = achievements.Select(a => a.Id).Concat(positions.Select(p => p.Id)).Concat(credentials.Select(c => c.Id)).ToHashSet();
        if (DocumentWriting.Parse(answer.Value!, known) is not { } content) return Fail([CareerErrors.DocumentWriteFailed]);
        var warnings = input.Rules is null ? [] : DocumentChecks.Check(content, input.Rules,
            achievements.ToDictionary(a => a.Id, a => a.Format), technologies.ToDictionary(t => t.Id, t => t.Name));
        return Ok(GeneratedDocumentDto.From(content, warnings));
    }
}
