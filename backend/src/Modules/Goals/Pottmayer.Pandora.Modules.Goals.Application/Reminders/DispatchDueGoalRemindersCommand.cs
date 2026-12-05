using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Goals.Application.Reminders;

public sealed record DispatchDueGoalRemindersInput;

/// <summary>Sends every goal reminder due now (GO-15 to GO-17). Returns how many went out.</summary>
public sealed class DispatchDueGoalRemindersCommand(DispatchDueGoalRemindersInput input)
    : CommandBase<DispatchDueGoalRemindersInput, int>(input);
