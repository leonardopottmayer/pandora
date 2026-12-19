using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Career.Domain.Errors;

public static class CareerErrors
{
    public static Error InvalidProfile =>
        Error.Validation("Career.InvalidProfile", "The name has up to 120 characters, the headline up to 200, the e-mail up to 200, the phone up to 40 and the location up to 120; each link needs a label and an http(s) address.");

    public static Error CompanyNotFound =>
        Error.NotFound("Career.CompanyNotFound", "The company was not found.");

    public static Error InvalidCompany =>
        Error.Validation("Career.InvalidCompany", "The name must have 1 to 120 characters, the location up to 120, and the website must be an http(s) address.");

    public static Error CompanyHasPositions =>
        Error.Conflict("Career.CompanyHasPositions", "The company has positions. Delete them first.");

    public static Error PositionNotFound =>
        Error.NotFound("Career.PositionNotFound", "The position was not found.");

    public static Error InvalidPosition =>
        Error.Validation("Career.InvalidPosition", "The title must have 1 to 120 characters, the employment type and work mode must be known values, the end cannot come before the start, and the summary has up to 2,000 characters.");

    public static Error PositionHasProjects =>
        Error.Conflict("Career.PositionHasProjects", "The position has projects. Delete them or move them to another position first.");

    public static Error SalaryNotFound =>
        Error.NotFound("Career.SalaryNotFound", "The salary was not found.");

    public static Error InvalidSalary =>
        Error.Validation("Career.InvalidSalary", "The amount cannot be negative, the currency is a three-letter code, the period is monthly, yearly or hourly, and the benefits and note have up to 1,000 characters.");

    public static Error ProjectNotFound =>
        Error.NotFound("Career.ProjectNotFound", "The project was not found.");

    public static Error InvalidProject =>
        Error.Validation("Career.InvalidProject", "The name must have 1 to 120 characters, the role up to 120, the texts up to 2,000, the links must be http(s) addresses, and the end cannot come before the start.");

    public static Error TechnologyNotFound =>
        Error.NotFound("Career.TechnologyNotFound", "One of the technologies was not found.");

    public static Error InvalidTechnology =>
        Error.Validation("Career.InvalidTechnology", "The name must have 1 to 60 characters and the category must be a known one.");

    public static Error TechnologyExists =>
        Error.Conflict("Career.TechnologyExists", "Another technology already has this name.");

    public static Error LogEntryNotFound =>
        Error.NotFound("Career.LogEntryNotFound", "The log entry was not found.");

    public static Error InvalidLogEntry =>
        Error.Validation("Career.InvalidLogEntry", "Write the entry (up to 4,000 characters) and pick a known kind.");

    public static Error ProjectOutsidePosition =>
        Error.Validation("Career.ProjectOutsidePosition", "The project belongs to another position.");

    public static Error CredentialNotFound =>
        Error.NotFound("Career.CredentialNotFound", "The credential was not found.");

    public static Error InvalidCredential =>
        Error.Validation("Career.InvalidCredential", "The title must have 1 to 200 characters, the kind must be a known one, the link an http(s) address, and the end cannot come before the start.");

    public static Error NotesPageNotFound =>
        Error.Validation("Career.NotesPageNotFound", "The Notes page does not exist or cannot be read.");

    public static Error InvalidImport =>
        Error.Validation("Career.InvalidImport", "Send a PDF or an image, or a text of up to 100,000 characters.");

    public static Error ImportNotFound =>
        Error.NotFound("Career.ImportNotFound", "The import was not found.");

    public static Error ImportFileNotFound =>
        Error.NotFound("Career.ImportFileNotFound", "The library file was not found.");

    public static Error ImportUnsupportedFile =>
        Error.Validation("Career.ImportUnsupportedFile", "Only PDF files and images can be imported.");

    public static Error DraftNotFound =>
        Error.NotFound("Career.DraftNotFound", "The draft was not found.");

    public static Error DraftNotPending =>
        Error.Conflict("Career.DraftNotPending", "The draft was already approved, merged or rejected.");

    public static Error InvalidDraft =>
        Error.Validation("Career.InvalidDraft", "The draft's fields are not valid for its kind.");

    public static Error DraftParentMissing =>
        Error.Validation("Career.DraftParentMissing", "The draft's company or position was rejected or is missing. Edit the draft and pick an existing one.");

    public static Error MergeTargetNotFound =>
        Error.NotFound("Career.MergeTargetNotFound", "Pick an existing record of the same kind to merge into.");

    public static Error DraftCannotMerge =>
        Error.Validation("Career.DraftCannotMerge", "A log entry draft cannot be merged; approve or reject it.");

    public static Error AchievementNotFound =>
        Error.NotFound("Career.AchievementNotFound", "The achievement was not found.");

    public static Error InvalidAchievement =>
        Error.Validation("Career.InvalidAchievement", "Write a title (up to 200 characters) and the finished text (up to 2,000), with a known format and language.");

    public static Error AchievementWriteFailed =>
        Error.Business("Career.AchievementWriteFailed", "The AI did not answer with an achievement. Try again or write it yourself.");

    public static Error AchievementNeedsSource =>
        Error.Validation("Career.AchievementNeedsSource", "Pick log entries, a project or write some notes for the AI to start from.");

    public static Error RuleProfileNotFound =>
        Error.NotFound("Career.RuleProfileNotFound", "The rule profile was not found.");

    public static Error InvalidRuleProfile =>
        Error.Validation("Career.InvalidRuleProfile", "Give the profile a name (up to 100 characters), a known language and format, pages from 1 to 10, and a minimum of bullets not above the maximum (0 to 20).");

    public static Error DocumentNotFound =>
        Error.NotFound("Career.DocumentNotFound", "The document was not found.");

    public static Error InvalidDocument =>
        Error.Validation("Career.InvalidDocument", "Give the document a title (up to 200 characters), a known kind, template and language, and content in the document format.");

    public static Error DocumentWriteFailed =>
        Error.Business("Career.DocumentWriteFailed", "The AI did not answer with a resume. Try again or assemble it yourself.");

    public static Error InvalidRefine =>
        Error.Validation("Career.InvalidRefine", "Say what to change (up to 2,000 characters) on a resume in the document format.");
}
