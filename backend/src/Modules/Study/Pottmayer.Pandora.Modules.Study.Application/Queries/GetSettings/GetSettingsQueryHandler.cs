using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Queries.GetSettings;

public sealed class GetSettingsQueryHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : QueryHandlerBase<GetSettingsQuery, StudySettingsDto>
{
    protected override async Task<Result<StudySettingsDto>> HandleAsync(GetSettingsQuery request, CancellationToken ct)
    {
        var settings = await factory.ExecuteAsync(StudyModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IStudySettingsRepository>().FindForUserAsync(request.Input.UserId, token),
            cancellationToken: ct);
        return Ok(StudySettingsDto.From(settings ?? StudySettings.Defaults(request.Input.UserId, timeProvider)));
    }
}
