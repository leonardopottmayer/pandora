using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Career;

/// <summary>
/// Covers the Career facts end to end (spec §6): profile, a company with positions, salaries and projects,
/// technology time, the daily log, credentials, Notes page links, the delete guards and owner scoping.
/// </summary>
[Collection("Integration")]
public sealed class CareerTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private const string Url = "/api/v1/career";

    private readonly HttpClient _client = factory.CreateClient();

    public Task InitializeAsync() => factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task The_profile_is_empty_until_saved_and_then_replaced_whole()
    {
        await AuthAsync("career0");
        var empty = await GetAsync<ProfileNode>($"{Url}/profile");
        Assert.Null(empty.FullName);
        Assert.Empty(empty.Links);

        var saved = await PutAsync<ProfileNode>($"{Url}/profile", new
        {
            fullName = "Ana Lima", headline = "Backend engineer", links = new[] { new { label = "GitHub", url = "https://github.com/ana" } },
        });
        Assert.Equal("Ana Lima", saved.FullName);
        Assert.Equal("https://github.com/ana", Assert.Single(saved.Links).Url);

        var bad = await _client.PutAsJsonAsync($"{Url}/profile", new { links = new[] { new { label = "x", url = "javascript:alert(1)" } } });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        Assert.Equal("Ana Lima", (await GetAsync<ProfileNode>($"{Url}/profile")).FullName);
    }

    [Fact]
    public async Task Technology_time_is_the_union_of_its_positions_and_projects()
    {
        await AuthAsync("career1");
        var csharp = await PostAsync<TechnologyNode>($"{Url}/technologies", new { name = "C#", category = "language" });
        // The picker creates on the fly: the same name, in any case, is the same technology.
        Assert.Equal(csharp.Id, (await PostAsync<TechnologyNode>($"{Url}/technologies", new { name = "c#" })).Id);
        var go = await PostAsync<TechnologyNode>($"{Url}/technologies", new { name = "Go" });
        Assert.Equal("other", go.Category);

        var acme = await PostAsync<IdNode>($"{Url}/companies", new { name = "Acme" });
        var dev = await PostAsync<PositionNode>($"{Url}/positions", new
        {
            companyId = acme.Id, title = "Developer", employmentType = "clt", startDate = "2020-01-01", endDate = "2020-12-31",
            technologyIds = new[] { csharp.Id },
        });
        Assert.Equal([csharp.Id], dev.TechnologyIds);
        // Overlaps the position (counted once) and runs three months past it.
        var project = await PostAsync<ProjectNode>($"{Url}/projects", new
        {
            positionId = dev.Id, name = "Billing", startDate = "2020-10-01", endDate = "2021-03-31", technologyIds = new[] { csharp.Id, go.Id },
        });
        // Without dates, a project counts its position's period.
        await PostAsync<ProjectNode>($"{Url}/projects", new { positionId = dev.Id, name = "Search", technologyIds = new[] { go.Id } });

        var technologies = await GetAsync<List<TechnologyNode>>($"{Url}/technologies");
        var cs = technologies.Single(t => t.Id == csharp.Id);
        Assert.Equal(15, cs.Months);
        Assert.Equal([dev.Id], cs.PositionIds);
        Assert.Equal([project.Id], cs.ProjectIds);
        Assert.Equal(15, technologies.Single(t => t.Id == go.Id).Months);

        var renamed = await _client.PutAsJsonAsync($"{Url}/technologies/{go.Id}", new { name = "C#", category = "language" });
        Assert.Equal(HttpStatusCode.Conflict, renamed.StatusCode);
    }

    [Fact]
    public async Task Salaries_belong_to_a_position_and_go_with_it()
    {
        await AuthAsync("career2");
        var acme = await PostAsync<IdNode>($"{Url}/companies", new { name = "Acme" });
        var position = await PostAsync<PositionNode>($"{Url}/positions", new
        {
            companyId = acme.Id, title = "Developer", employmentType = "pj", startDate = "2022-03-01",
        });
        Assert.Null(position.EndDate);

        await PostAsync<JsonObject>($"{Url}/salaries", new { positionId = position.Id, effectiveFrom = "2022-03-01", amount = 8000.5m, currency = "brl", period = "monthly" });
        await PostAsync<JsonObject>($"{Url}/salaries", new { positionId = position.Id, effectiveFrom = "2023-03-01", amount = 9500m, currency = "BRL", period = "monthly" });
        var salaries = await GetAsync<List<JsonObject>>($"{Url}/salaries?positionId={position.Id}");
        Assert.Equal([8000.5m, 9500m], salaries.Select(s => s["amount"]!.Dec()));
        Assert.All(salaries, s => Assert.Equal("BRL", s["currency"]!.GetValue<string>()));

        // A company with positions, or a position with projects, is not deleted.
        Assert.Equal(HttpStatusCode.Conflict, (await _client.DeleteAsync($"{Url}/companies/{acme.Id}")).StatusCode);
        var project = await PostAsync<ProjectNode>($"{Url}/projects", new { positionId = position.Id, name = "Billing" });
        Assert.Equal(HttpStatusCode.Conflict, (await _client.DeleteAsync($"{Url}/positions/{position.Id}")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"{Url}/projects/{project.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"{Url}/positions/{position.Id}")).StatusCode);
        Assert.Empty(await GetAsync<List<JsonObject>>($"{Url}/salaries"));
        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"{Url}/companies/{acme.Id}")).StatusCode);
    }

    [Fact]
    public async Task A_log_entry_takes_its_position_from_the_project_and_filters_by_period_project_and_kind()
    {
        await AuthAsync("career3");
        var acme = await PostAsync<IdNode>($"{Url}/companies", new { name = "Acme" });
        var position = await PostAsync<PositionNode>($"{Url}/positions", new { companyId = acme.Id, title = "Dev", employmentType = "clt", startDate = "2024-01-01" });
        var other = await PostAsync<PositionNode>($"{Url}/positions", new { companyId = acme.Id, title = "Lead", employmentType = "clt", startDate = "2025-01-01" });
        var project = await PostAsync<ProjectNode>($"{Url}/projects", new { positionId = position.Id, name = "Billing" });
        var sql = await PostAsync<TechnologyNode>($"{Url}/technologies", new { name = "SQL" });

        var entry = await PostAsync<LogEntryNode>($"{Url}/log-entries", new
        {
            occurredOn = "2026-12-01", kind = "decision", text = "Kept the outbox", projectId = project.Id, technologyIds = new[] { sql.Id },
        });
        Assert.Equal(position.Id, entry.PositionId);
        Assert.Equal([sql.Id], entry.TechnologyIds);
        await PostAsync<LogEntryNode>($"{Url}/log-entries", new { occurredOn = "2026-11-01", kind = "learning", text = "Read about FSRS" });
        // Without a date, the entry is the user's today.
        var today = await PostAsync<LogEntryNode>($"{Url}/log-entries", new { kind = "note", text = "Quick note" });
        Assert.True(today.OccurredOn > new DateOnly(2026, 1, 1));

        var mismatch = await _client.PostAsJsonAsync($"{Url}/log-entries", new { kind = "note", text = "x", positionId = other.Id, projectId = project.Id });
        Assert.Equal(HttpStatusCode.BadRequest, mismatch.StatusCode);

        Assert.Equal(["Kept the outbox"], (await GetAsync<List<LogEntryNode>>($"{Url}/log-entries?projectId={project.Id}")).Select(e => e.Text));
        Assert.Equal(["Read about FSRS"], (await GetAsync<List<LogEntryNode>>($"{Url}/log-entries?kind=learning")).Select(e => e.Text));
        Assert.Equal(["Kept the outbox", "Read about FSRS"],
            (await GetAsync<List<LogEntryNode>>($"{Url}/log-entries?from=2026-11-01&to=2026-12-01")).Select(e => e.Text));
        // A log entry adds no time, but counts as a use.
        var technology = Assert.Single(await GetAsync<List<TechnologyNode>>($"{Url}/technologies"));
        Assert.Equal((0, 1), (technology.Months, technology.LogEntries));

        // Deleting the project keeps the entry, without the project.
        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"{Url}/projects/{project.Id}")).StatusCode);
        var kept = (await GetAsync<List<LogEntryNode>>($"{Url}/log-entries")).Single(e => e.Id == entry.Id);
        Assert.Null(kept.ProjectId);
    }

    [Fact]
    public async Task A_Notes_page_link_must_be_a_page_the_user_can_read_and_survives_its_deletion()
    {
        await AuthAsync("career4-other");
        var foreign = await PostAsync<IdNode>("/api/v1/notes/pages", new { title = "Not yours" });

        await AuthAsync("career4");
        var page = await PostAsync<IdNode>("/api/v1/notes/pages", new { title = "Acme notes" });
        var refused = await _client.PostAsJsonAsync($"{Url}/companies", new { name = "Acme", notesPageId = foreign.Id });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);

        var company = await PostAsync<CompanyNode>($"{Url}/companies", new { name = "Acme", notesPageId = page.Id });
        Assert.Equal(page.Id, company.NotesPageId);

        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"/api/v1/notes/pages/{page.Id}")).StatusCode);
        // The dangling link stays, and the rest of the company can still be saved.
        var renamed = await PutAsync<CompanyNode>($"{Url}/companies/{company.Id}", new { name = "Acme Inc", notesPageId = page.Id });
        Assert.Equal(("Acme Inc", page.Id), (renamed.Name, renamed.NotesPageId));
    }

    [Fact]
    public async Task Another_users_records_are_not_found()
    {
        await AuthAsync("career5-owner");
        var company = await PostAsync<IdNode>($"{Url}/companies", new { name = "Acme" });
        var credential = await PostAsync<IdNode>($"{Url}/credentials", new { kind = "certification", title = "AWS SAA" });
        var technology = await PostAsync<IdNode>($"{Url}/technologies", new { name = "AWS" });

        await AuthAsync("career5");
        Assert.Empty(await GetAsync<List<CompanyNode>>($"{Url}/companies"));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PutAsJsonAsync($"{Url}/companies/{company.Id}", new { name = "Mine" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"{Url}/credentials/{credential.Id}")).StatusCode);
        var position = await _client.PostAsJsonAsync($"{Url}/positions", new { companyId = company.Id, title = "Dev", employmentType = "clt", startDate = "2024-01-01" });
        Assert.Equal(HttpStatusCode.NotFound, position.StatusCode);

        var mine = await PostAsync<IdNode>($"{Url}/companies", new { name = "Mine" });
        var linked = await _client.PostAsJsonAsync($"{Url}/positions", new
        {
            companyId = mine.Id, title = "Dev", employmentType = "clt", startDate = "2024-01-01", technologyIds = new[] { technology.Id },
        });
        Assert.Equal(HttpStatusCode.NotFound, linked.StatusCode);
    }

    private async Task AuthAsync(string username) =>
        await IdentityHelper.AuthenticateAsync(_client, factory.ConnectionString, $"{username}@example.com", username);

    private async Task<T> PostAsync<T>(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"POST {url}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private async Task<T> PutAsync<T>(string url, object body)
    {
        var response = await _client.PutAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"PUT {url}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private async Task<T> GetAsync<T>(string url) => (await _client.GetFromJsonAsync<Envelope<T>>(url))!.Data;

    private sealed record Envelope<T>(T Data);
    private sealed record IdNode(Guid Id);
    private sealed record LinkNode(string Label, string Url);
    private sealed record ProfileNode(string? FullName, string? Headline, List<LinkNode> Links);
    private sealed record CompanyNode(Guid Id, string Name, Guid? NotesPageId);
    private sealed record PositionNode(Guid Id, DateOnly? EndDate, List<Guid> TechnologyIds);
    private sealed record ProjectNode(Guid Id, Guid? PositionId, List<Guid> TechnologyIds);
    private sealed record TechnologyNode(Guid Id, string Category, int Months, List<Guid> PositionIds, List<Guid> ProjectIds, int LogEntries);
    private sealed record LogEntryNode(Guid Id, DateOnly OccurredOn, string Text, Guid? PositionId, Guid? ProjectId, List<Guid> TechnologyIds);
}
