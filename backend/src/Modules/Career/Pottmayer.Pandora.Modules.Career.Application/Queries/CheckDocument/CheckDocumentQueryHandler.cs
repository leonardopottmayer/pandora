using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Career.Domain.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.CheckDocument;

public sealed class CheckDocumentQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<CheckDocumentQuery, IReadOnlyList<DocumentWarning>>
{
    protected override async Task<Result<IReadOnlyList<DocumentWarning>>> HandleAsync(CheckDocumentQuery request, CancellationToken ct)
    {
        var input = request.Input;
        if (DocumentContent.Parse(input.Content) is not { } content) return Fail([CareerErrors.InvalidDocument]);
        var (achievements, technologies) = await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
            (await ctx.AcquireRepository<IAchievementRepository>().ListForUserAsync(input.UserId, token),
             await ctx.AcquireRepository<ITechnologyRepository>().ListForUserAsync(input.UserId, token)), cancellationToken: ct);
        return Ok(DocumentChecks.Check(content, input.Rules,
            achievements.ToDictionary(a => a.Id, a => a.Format), technologies.ToDictionary(t => t.Id, t => t.Name)));
    }
}
