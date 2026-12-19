namespace Pottmayer.Pandora.Modules.Career.Domain.Values;

/// <summary>How a position was contracted (car003.employment_type).</summary>
public static class EmploymentTypes
{
    public static readonly IReadOnlySet<string> All = new HashSet<string> { "clt", "pj", "intern", "freelance", "other" };
}

/// <summary>Where a position's work happened (car003.work_mode).</summary>
public static class WorkModes
{
    public static readonly IReadOnlySet<string> All = new HashSet<string> { "onsite", "hybrid", "remote" };
}

/// <summary>What a salary amount is paid per (car004.period).</summary>
public static class SalaryPeriods
{
    public static readonly IReadOnlySet<string> All = new HashSet<string> { "monthly", "yearly", "hourly" };
}

/// <summary>The groups a resume's skills section uses (car006.category).</summary>
public static class TechnologyCategories
{
    public static readonly IReadOnlySet<string> All =
        new HashSet<string> { "language", "framework", "database", "cloud", "tool", "practice", "other" };
}

/// <summary>What a log entry records (car008.kind).</summary>
public static class LogEntryKinds
{
    public static readonly IReadOnlySet<string> All = new HashSet<string> { "decision", "delivery", "learning", "problem", "note" };
}

/// <summary>Education and the like (car011.kind).</summary>
public static class CredentialKinds
{
    public static readonly IReadOnlySet<string> All = new HashSet<string> { "education", "certification", "course", "language", "award" };
}

/// <summary>What an import reads (car012.source).</summary>
public static class ImportSources
{
    public const string File = "file";
    public const string Text = "text";
}

/// <summary>Where an import was started (car012.origin).</summary>
public static class ImportOrigins
{
    public const string App = "app";
    public const string Mcp = "mcp";

    public static readonly IReadOnlySet<string> All = new HashSet<string> { App, Mcp };
}

/// <summary>Where an import stands (car012.status).</summary>
public static class ImportStatuses
{
    public const string Queued = "queued";
    public const string Reading = "reading";
    public const string Read = "read";
    public const string Failed = "failed";
}

/// <summary>What a draft would become (car013.kind).</summary>
public static class DraftKinds
{
    public const string Company = "company";
    public const string Position = "position";
    public const string Project = "project";
    public const string Credential = "credential";
    public const string LogEntry = "log-entry";

    public static readonly IReadOnlySet<string> All = new HashSet<string> { Company, Position, Project, Credential, LogEntry };

    /// <summary>The order "approve all" follows, parents first.</summary>
    public static int Order(string kind) => kind switch
    {
        Company => 0,
        Position => 1,
        Project => 2,
        _ => 3,
    };
}

/// <summary>Who proposed a draft (car013.origin).</summary>
public static class DraftOrigins
{
    public const string Import = "import";
    public const string Assistant = "assistant";
}

/// <summary>Where a draft stands (car013.status).</summary>
public static class DraftStatuses
{
    public const string Pending = "pending";
    public const string Approved = "approved";
    public const string Rejected = "rejected";
    public const string Merged = "merged";
}

/// <summary>How an achievement is written (car009.format): STAR, XYZ or free text.</summary>
public static class AchievementFormats
{
    public const string Star = "star";
    public const string Xyz = "xyz";
    public const string Free = "free";

    public static readonly IReadOnlySet<string> All = new HashSet<string> { Star, Xyz, Free };
}

/// <summary>The languages an achievement is written in (car009.language).</summary>
public static class AchievementLanguages
{
    public static readonly IReadOnlySet<string> All = new HashSet<string> { "pt-BR", "en" };
}

/// <summary>The format a rule profile asks bullets to come from (car014.achievement_format).</summary>
public static class RuleAchievementFormats
{
    public const string Any = "any";

    public static readonly IReadOnlySet<string> All = new HashSet<string> { AchievementFormats.Star, AchievementFormats.Xyz, Any };
}

/// <summary>What a document is (car015.kind). C4 builds resumes; LinkedIn and GitHub come in C6.</summary>
public static class DocumentKinds
{
    public const string Resume = "resume";
    public const string LinkedIn = "linkedin";
    public const string GitHub = "github";

    public static readonly IReadOnlySet<string> All = new HashSet<string> { Resume, LinkedIn, GitHub };
}

/// <summary>The resume templates the frontend renders (car015.template_key).</summary>
public static class DocumentTemplates
{
    public static readonly IReadOnlySet<string> All = new HashSet<string> { "classic", "compact", "two-column" };
}

/// <summary>Who wrote a document's content (car015.origin).</summary>
public static class DocumentOrigins
{
    public const string Manual = "manual";

    public static readonly IReadOnlySet<string> All = new HashSet<string> { Manual, "ai" };
}
