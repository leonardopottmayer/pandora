using System.Globalization;
using System.Text.Json;
using Pottmayer.Pandora.Modules.Career.Application.Drafts;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Values;

namespace Pottmayer.Pandora.Modules.Career.Application.Imports;

/// <summary>One item AI found: what it would become, its key inside the import and its fields.</summary>
public sealed record ImportItem(string Kind, string? Ref, string Payload);

/// <summary>What AI is asked when reading a resume or a profile text, and how its answer turns into draft items.</summary>
public static class ImportReading
{
    public const string Instruction = """
        You read a resume or a professional profile (LinkedIn, a portfolio) and extract the person's career history.
        Answer with JSON only, no prose and no code fence, in this shape:
        {
          "companies": [{ "ref": "c1", "name": "...", "website": null, "location": null }],
          "positions": [{ "ref": "p1", "companyRef": "c1", "title": "...", "employmentType": "clt|pj|intern|freelance|other",
                          "workMode": "onsite|hybrid|remote", "startDate": "YYYY-MM-DD", "endDate": null,
                          "summary": "...", "technologies": ["C#", "PostgreSQL"] }],
          "projects": [{ "ref": "j1", "positionRef": "p1", "name": "...", "context": "...", "role": "...", "summary": "...",
                         "impact": "...", "startDate": null, "endDate": null, "url": null, "repositoryUrl": null,
                         "technologies": [] }],
          "credentials": [{ "kind": "education|certification|course|language|award", "title": "...", "institution": "...",
                            "level": null, "startDate": null, "endDate": null, "url": null, "details": null }]
        }
        Rules:
        - Every position names its company through companyRef; every company appears once.
        - A promotion is a new position at the same company.
        - Dates are YYYY-MM-DD; when only the month is known use day 01, when only the year use 01-01.
          A current position has endDate null.
        - employmentType is "other" when the text does not say; workMode is null when it does not say.
        - A project with no position (a personal one) has positionRef null.
        - Technologies are names only, as written in the text.
        - Unknown fields are null. Never invent anything that is not in the text.
        - Keep the text's language for summaries and descriptions.
        """;

    /// <summary>The items of an AI answer, or null when it is not the JSON asked for. Items without a name or title are dropped.</summary>
    public static IReadOnlyList<ImportItem>? Parse(string answer)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(StripFence(answer));
        }
        catch (JsonException)
        {
            return null;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;

            var items = new List<ImportItem>();
            foreach (var c in Array(root, "companies"))
            {
                if (Str(c, "name") is not { } name) continue;
                items.Add(new(DraftKinds.Company, Ref(c), DraftPayloads.Write(
                    new CompanyDraft(name, Str(c, "website"), Str(c, "location")))));
            }
            foreach (var p in Array(root, "positions"))
            {
                if (Str(p, "title") is not { } title) continue;
                var employment = Str(p, "employmentType");
                var workMode = Str(p, "workMode");
                items.Add(new(DraftKinds.Position, Ref(p), DraftPayloads.Write(new PositionDraft(
                    Str(p, "companyRef"), null, title,
                    employment is not null && EmploymentTypes.All.Contains(employment) ? employment : "other",
                    workMode is not null && WorkModes.All.Contains(workMode) ? workMode : null,
                    Date(p, "startDate"), Date(p, "endDate"), Str(p, "summary"), Names(p)))));
            }
            foreach (var j in Array(root, "projects"))
            {
                if (Str(j, "name") is not { } name) continue;
                items.Add(new(DraftKinds.Project, Ref(j), DraftPayloads.Write(new ProjectDraft(
                    Str(j, "positionRef"), null, name, Str(j, "context"), Str(j, "role"), Str(j, "summary"),
                    Str(j, "impact"), Date(j, "startDate"), Date(j, "endDate"), Str(j, "url"), Str(j, "repositoryUrl"),
                    Names(j)))));
            }
            foreach (var c in Array(root, "credentials"))
            {
                if (Str(c, "title") is not { } title) continue;
                var kind = Str(c, "kind");
                items.Add(new(DraftKinds.Credential, Ref(c), DraftPayloads.Write(new CredentialDraft(
                    kind is not null && CredentialKinds.All.Contains(kind) ? kind : "course", title, Str(c, "institution"),
                    Str(c, "level"), Date(c, "startDate"), Date(c, "endDate"), Str(c, "url"), Str(c, "details")))));
            }
            return items;
        }
    }

    internal static string StripFence(string answer)
    {
        var text = answer.Trim();
        if (!text.StartsWith("```", StringComparison.Ordinal)) return text;
        var start = text.IndexOf('\n');
        var end = text.LastIndexOf("```", StringComparison.Ordinal);
        return start >= 0 && end > start ? text[(start + 1)..end] : text;
    }

    private static IEnumerable<JsonElement> Array(JsonElement root, string name) =>
        root.TryGetProperty(name, out var array) && array.ValueKind == JsonValueKind.Array
            ? array.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object)
            : [];

    private static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString())
            ? v.GetString()!.Trim()
            : null;

    private static string? Ref(JsonElement e) => Str(e, "ref") is { } r ? r[..Math.Min(r.Length, Draft.RefMaxLength)] : null;

    /// <summary>A date written as YYYY-MM-DD, YYYY-MM or YYYY.</summary>
    private static DateOnly? Date(JsonElement e, string name) =>
        Str(e, name) is { } s
        && DateOnly.TryParseExact(s, ["yyyy-MM-dd", "yyyy-MM", "yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d
            : null;

    private static IReadOnlyList<string>? Names(JsonElement e) =>
        e.TryGetProperty("technologies", out var v) && v.ValueKind == JsonValueKind.Array
            ? [.. v.EnumerateArray().Where(t => t.ValueKind == JsonValueKind.String)
                .Select(t => t.GetString()!.Trim()).Where(t => t.Length is > 0 and <= Technology.NameMaxLength).Distinct()]
            : null;
}
