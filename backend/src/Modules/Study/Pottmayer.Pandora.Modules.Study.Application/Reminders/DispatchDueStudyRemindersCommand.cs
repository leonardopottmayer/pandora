using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Study.Application.Reminders;

public sealed record DispatchDueStudyRemindersInput;

/// <summary>Sends every daily study reminder due now (spec §9). Returns how many went out.</summary>
public sealed class DispatchDueStudyRemindersCommand(DispatchDueStudyRemindersInput input)
    : CommandBase<DispatchDueStudyRemindersInput, int>(input);
