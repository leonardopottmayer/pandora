namespace Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands;

/// <summary>
/// The area of the user's data a tool belongs to. The user chooses, per area, whether tool results go back
/// to the model (so it can add up, compare and chain steps) or only to the user, as a content-free line
/// for the model.
/// </summary>
public enum AssistantDomain
{
    Agenda,
    Finances,
    Notes,

    /// <summary>Goals (G3). Not shared with the model yet: its results go only to the user.</summary>
    Goals,

    /// <summary>Projects work items (J7). Not shared with the model: its results go only to the user.</summary>
    Projects,

    /// <summary>Career log drafts (C2). Not shared with the model: its results go only to the user.</summary>
    Career,
}
