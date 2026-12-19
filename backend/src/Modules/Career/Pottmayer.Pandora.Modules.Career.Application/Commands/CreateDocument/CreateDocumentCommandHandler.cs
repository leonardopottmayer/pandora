using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Pandora.Modules.Career.Domain.Values;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateDocument;

public sealed class CreateDocumentCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<CreateDocumentCommand, DocumentDto>
{
    protected override async Task<Result<DocumentDto>> HandleAsync(CreateDocumentCommand request, CancellationToken ct)
    {
        var i = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            // A copy keeps the rules of the document it copies; a new one copies its profile's.
            RuleSet? rules = null;
            if (i.CopiedFromId is { } copiedFromId)
            {
                var original = await ctx.AcquireRepository<IDocumentRepository>().FindForUserAsync(copiedFromId, i.UserId, token);
                if (original is null) return Fail([CareerErrors.DocumentNotFound]);
                rules = original.RuleProfileId == i.RuleProfileId ? original.RuleSet() : null;
            }
            if (rules is null && i.RuleProfileId is { } profileId)
            {
                var profile = await ctx.AcquireRepository<IRuleProfileRepository>().FindForUserAsync(profileId, i.UserId, token);
                if (profile is null) return Fail([CareerErrors.RuleProfileNotFound]);
                rules = profile.ToRuleSet();
            }

            var document = Document.Create(i.UserId, new DocumentFields(i.Kind, i.Title, i.Note, i.Target, i.TemplateKey, i.Language, i.RuleProfileId,
                rules, i.Content), i.Origin ?? DocumentOrigins.Manual, i.CopiedFromId, timeProvider);
            if (document.IsFailure) return Fail([.. document.Errors]);
            await ctx.AcquireRepository<IDocumentRepository>().AddAsync(document.Value!, token);
            return Ok(DocumentDto.From(document.Value!));
        }, cancellationToken: ct);
    }
}
