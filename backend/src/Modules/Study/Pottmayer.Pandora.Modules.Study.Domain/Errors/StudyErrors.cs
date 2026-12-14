using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Study.Domain.Errors;

public static class StudyErrors
{
    public static Error TopicNotFound =>
        Error.NotFound("Study.TopicNotFound", "The topic was not found.");

    public static Error InvalidSettings =>
        Error.Validation("Study.InvalidSettings", "The reminder time must be HH:mm, and the default daily limits 0 to 1,000 new cards and 0 to 10,000 reviews.");

    public static Error InvalidTopic =>
        Error.Validation("Study.InvalidTopic", "The name must have 1 to 80 characters, the description up to 500, and the daily limits 0 to 1,000 new cards and 0 to 10,000 reviews.");

    public static Error InvalidParent =>
        Error.Validation("Study.InvalidParent", "The parent topic does not exist, or is the topic itself or one of its subtopics.");

    public static Error UnknownScheduler =>
        Error.Validation("Study.UnknownScheduler", "The review method is not one of the supported ones.");

    public static Error SourceNotFound =>
        Error.NotFound("Study.SourceNotFound", "The source was not found.");

    public static Error SourceUnavailable =>
        Error.Validation("Study.SourceUnavailable", "The Notes folder or page does not exist or cannot be read.");

    public static Error SourceAlreadyAdded =>
        Error.Conflict("Study.SourceAlreadyAdded", "This folder or page is already a source of the topic.");

    public static Error CardNotFound =>
        Error.NotFound("Study.CardNotFound", "The card was not found.");

    public static Error UnknownCardKind =>
        Error.Validation("Study.UnknownCardKind", "The card kind is not one of the supported ones.");

    public static Error UnknownGrader =>
        Error.Validation("Study.UnknownGrader", "The grader is not one of the supported ones.");

    public static Error InvalidCardContent(string detail) =>
        Error.Validation("Study.InvalidCardContent", detail);

    public static Error InvalidStatus =>
        Error.Validation("Study.InvalidStatus", "The status is not one of active, suspended or archived.");

    public static Error CardNotActive =>
        Error.Conflict("Study.CardNotActive", "Only an active card can be reviewed.");

    public static Error InvalidRating =>
        Error.Validation("Study.InvalidRating", "The rating must be again, hard, good or easy.");

    public static Error ReviewNotFound =>
        Error.NotFound("Study.ReviewNotFound", "The review was not found.");

    public static Error NotLastReview =>
        Error.Conflict("Study.NotLastReview", "Only the card's last review can be undone.");

    public static Error NotADraft =>
        Error.Conflict("Study.NotADraft", "Only a draft card can be accepted or discarded.");

    public static Error DraftStatus =>
        Error.Conflict("Study.DraftStatus", "A draft card is accepted or discarded, not given a status.");

    public static Error InvalidGeneration =>
        Error.Validation("Study.InvalidGeneration", "Pick at least one card kind and between 1 and 20 cards per page.");

    public static Error PageNotInTopic =>
        Error.Validation("Study.PageNotInTopic", "The page is not covered by any source of the topic.");

    public static Error EmptyPage =>
        Error.Validation("Study.EmptyPage", "The page has no text to make cards from.");

    public static Error InvalidGrade =>
        Error.Validation("Study.InvalidGrade", "The assistant did not return a rating.");

    public static Error InvalidSuggestions =>
        Error.Validation("Study.InvalidSuggestions", "The assistant did not return topic suggestions. Try again.");

    public static Error InvalidStarterPage =>
        Error.Validation("Study.InvalidStarterPage", "The assistant did not write a page. Try again.");

    public static Error InvalidGeneratedCards =>
        Error.Validation("Study.InvalidGeneratedCards", "The assistant did not return a list of cards. Try again.");
}
