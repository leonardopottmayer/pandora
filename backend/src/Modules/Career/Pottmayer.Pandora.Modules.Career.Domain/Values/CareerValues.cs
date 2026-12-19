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
