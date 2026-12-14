using System.Text.Json.Nodes;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Study.Domain.Cards;

/// <summary>A kind of card (spec §4.2), registered under its key.</summary>
public interface ICardKind
{
    string Key { get; }

    /// <summary>The grader used when the card does not choose one.</summary>
    string DefaultGrader { get; }

    Result Validate(JsonObject content);

    /// <summary>What the screen shows before the answer: never the answer itself.</summary>
    JsonObject ForReview(JsonObject content);
}
