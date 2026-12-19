using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Pandora.Modules.Career.Domain.Values;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateDocument;

public sealed class UpdateDocumentCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateDocumentCommand, DocumentDto>
{
    protected override async Task<Result<DocumentDto>> HandleAsync(UpdateDocumentCommand request, CancellationToken ct)
    {
        var i = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var documents = ctx.AcquireRepository<IDocumentRepository>();
            var document = await documents.FindForUserAsync(i.DocumentId, i.UserId, token);
            if (document is null) return Fail([CareerErrors.DocumentNotFound]);

            // The same profile keeps the saved copy; another one is copied now.
            var rules = document.RuleSet();
            if (i.RuleProfileId != document.RuleProfileId)
            {
                rules = null;
                if (i.RuleProfileId is { } profileId)
                {
                    var profile = await ctx.AcquireRepository<IRuleProfileRepository>().FindForUserAsync(profileId, i.UserId, token);
                    if (profile is null) return Fail([CareerErrors.RuleProfileNotFound]);
                    rules = profile.ToRuleSet();
                }
            }

            var updated = document.Update(new DocumentFields(document.Kind, i.Title, i.Note, i.Target, i.TemplateKey, i.Language, i.RuleProfileId,
                rules, i.Content), timeProvider);
            if (updated.IsFailure) return Fail([.. updated.Errors]);
            await documents.UpdateAsync(document, token);
            return Ok(DocumentDto.From(document));
        }, cancellationToken: ct);
    }
}
