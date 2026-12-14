using System.Globalization;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.UpdateSettings;

public sealed class UpdateSettingsCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateSettingsCommand, StudySettingsDto>
{
    protected override async Task<Result<StudySettingsDto>> HandleAsync(UpdateSettingsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!TimeOnly.TryParseExact(input.ReminderTime, ["HH:mm", "HH:mm:ss"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            return Fail([StudyErrors.InvalidSettings]);

        return await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var repository = ctx.AcquireRepository<IStudySettingsRepository>();
            var existing = await repository.FindForUserAsync(input.UserId, token);
            var settings = existing ?? StudySettings.Defaults(input.UserId, timeProvider);

            var updated = settings.Update(input.ReminderEnabled, time, input.DefaultNewCardsPerDay, input.DefaultReviewsPerDay, timeProvider);
            if (updated.IsFailure) return Fail([.. updated.Errors]);

            if (existing is null) await repository.AddAsync(settings, token);
            else await repository.UpdateAsync(settings, token);
            return Ok(StudySettingsDto.From(settings));
        }, cancellationToken: ct);
    }
}
