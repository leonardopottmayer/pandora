namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>
/// An allowed move between two states of one item type (prj006), with the reasons it may carry. A type with no
/// transitions lets an item move between any of its states.
/// </summary>
public sealed class Transition
{
    public Guid ItemTypeId { get; private set; }
    public Guid FromStateId { get; private set; }
    public Guid ToStateId { get; private set; }
    public string[] Reasons { get; private set; } = [];

    public const int ReasonMaxLength = 60;

    private Transition() { }

    internal static Transition Create(Guid itemTypeId, Guid fromStateId, Guid toStateId, string[] reasons) =>
        new() { ItemTypeId = itemTypeId, FromStateId = fromStateId, ToStateId = toStateId, Reasons = reasons };

    internal void SetReasons(string[] reasons) => Reasons = reasons;
}
