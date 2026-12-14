using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.UpdateSettings;

/// <param name="ReminderTime">Local time in the user's zone, "HH:mm".</param>
public sealed record UpdateSettingsInput(
    Guid UserId, bool ReminderEnabled, string ReminderTime, int DefaultNewCardsPerDay, int DefaultReviewsPerDay);

[RequiresPermission(StudyPermissions.Topics.Update)]
public sealed class UpdateSettingsCommand(UpdateSettingsInput input) : CommandBase<UpdateSettingsInput, StudySettingsDto>(input);
