using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Career;

/// <summary>
/// Covers Career achievements (spec §8): CRUD with sources and technologies, the position coming from the project,
/// technology time untouched by achievements, what survives a delete, and "Write with AI" with a fake model that
/// must never see a salary.
/// </summary>
[Collection("Integration")]
public sealed class CareerAchievementTests : IAsyncLifetime
{
    private const string Url = "/api/v1/career";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly WebApplicationFactory<Program> _host;
    private readonly HttpClient _client;
    private readonly FakeAi _ai = new();

    public CareerAchievementTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<ITextCompletion>(_ai)));
        _client = _host.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public async Task DisposeAsync() { _client.Dispose(); await _host.DisposeAsync(); }

    [Fact]
    public async Task An_achievement_keeps_its_sources_and_technologies_and_adds_no_time()
    {
        await AuthAsync("ach1");
        var (position, project) = await SeedAsync();
        var kafka = await PostAsync<IdNode>($"{Url}/technologies", new { name = "Kafka" });
        var entry = await PostAsync<IdNode>($"{Url}/log-entries", new { occurredOn = "2022-05-01", kind = "delivery", text = "Shipped the queue", projectId = project });

        var created = await PostAsync<AchievementNode>($"{Url}/achievements", new
        {
            projectId = project, title = "Faster billing", format = "xyz", action = "moving it to a queue", result = "Cut billing time",
            metric = "40%", text = "Cut billing time by 40% by moving it to a queue.", language = "en",
            technologyIds = new[] { kafka.Id }, logEntryIds = new[] { entry.Id },
        });
        Assert.Equal(position, created.PositionId);

        var listed = Assert.Single(await GetAsync<List<AchievementNode>>($"{Url}/achievements"));
        Assert.Equal([kafka.Id], listed.TechnologyIds);
        Assert.Equal([entry.Id], listed.LogEntryIds);
        Assert.Equal(0, (await GetAsync<List<TechnologyNode>>($"{Url}/technologies")).Single(t => t.Id == kafka.Id).Months);

        // Another user's log entry is not found.
        var other = await PostAsync<IdNode>($"{Url}/log-entries", new { kind = "note", text = "mine" });
        await AuthAsync("ach1-other");
        var refused = await _client.PostAsJsonAsync($"{Url}/achievements", new
        {
            title = "x", format = "free", text = "x", language = "en", logEntryIds = new[] { other.Id },
        });
        Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
    }

    [Fact]
    public async Task Deleting_a_source_keeps_the_achievement_and_deleting_the_achievement_keeps_the_entry()
    {
        await AuthAsync("ach2");
        var entry = await PostAsync<IdNode>($"{Url}/log-entries", new { kind = "delivery", text = "Shipped" });
        var keep = await PostAsync<IdNode>($"{Url}/log-entries", new { kind = "delivery", text = "Kept" });
        var achievement = await PostAsync<AchievementNode>($"{Url}/achievements", new
        {
            title = "Shipped", format = "free", text = "Shipped it.", language = "pt-BR", logEntryIds = new[] { entry.Id, keep.Id },
        });

        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"{Url}/log-entries/{entry.Id}")).StatusCode);
        Assert.Equal([keep.Id], Assert.Single(await GetAsync<List<AchievementNode>>($"{Url}/achievements")).LogEntryIds);

        var update = await _client.PutAsJsonAsync($"{Url}/achievements/{achievement.Id}", new
        {
            title = "Shipped", format = "free", text = "Shipped it fast.", language = "pt-BR", logEntryIds = Array.Empty<Guid>(),
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Empty(Assert.Single(await GetAsync<List<AchievementNode>>($"{Url}/achievements")).LogEntryIds);

        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"{Url}/achievements/{achievement.Id}")).StatusCode);
        Assert.Single(await GetAsync<List<IdNode>>($"{Url}/log-entries"));
    }

    [Fact]
    public async Task Write_with_AI_proposes_from_the_work_without_salaries_and_saves_nothing()
    {
        await AuthAsync("ach3");
        var (position, project) = await SeedAsync();
        await PostAsync<IdNode>($"{Url}/salaries", new { positionId = position, effectiveFrom = "2020-01-01", amount = 12345.67m, currency = "BRL", period = "monthly" });
        var entry = await PostAsync<IdNode>($"{Url}/log-entries", new { kind = "delivery", text = "Moved billing to a queue", projectId = project });
        _ai.Reply = Result<string>.Success("""
            { "title": "Faster billing", "situation": "Billing was slow", "task": "Speed it up", "action": "Moved it to a queue",
              "result": "Billing got faster", "metric": null, "text": "Moved billing to a queue, making it faster.",
              "missing": ["Which number shows the result?"] }
            """);

        var proposal = await PostAsync<ProposalNode>($"{Url}/achievements/write", new
        {
            format = "star", language = "en", logEntryIds = new[] { entry.Id }, projectId = project, notes = "Support tickets dropped",
        });
        Assert.Equal("Faster billing", proposal.Title);
        Assert.Equal(["Which number shows the result?"], proposal.Missing);
        Assert.Contains("Moved billing to a queue", _ai.LastText);
        Assert.Contains("Billing", _ai.LastText);
        Assert.Contains("Support tickets dropped", _ai.LastText);
        Assert.DoesNotContain("12345", _ai.LastText!.Replace(".", "").Replace(",", ""));
        Assert.Empty(await GetAsync<List<AchievementNode>>($"{Url}/achievements"));

        _ai.Reply = Result<string>.Success("no");
        // An answer that is not an achievement is an error, and there must be something to write from.
        Assert.False((await _client.PostAsJsonAsync($"{Url}/achievements/write", new { format = "star", language = "en", projectId = project })).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync($"{Url}/achievements/write",
            new { format = "star", language = "en" })).StatusCode);
    }

    private async Task<(Guid Position, Guid Project)> SeedAsync()
    {
        var company = await PostAsync<IdNode>($"{Url}/companies", new { name = "Acme" });
        var position = await PostAsync<IdNode>($"{Url}/positions", new { companyId = company.Id, title = "Developer", employmentType = "clt", startDate = "2020-01-01" });
        var project = await PostAsync<IdNode>($"{Url}/projects", new { positionId = position.Id, name = "Billing", context = "Billing was slow" });
        return (position.Id, project.Id);
    }

    private async Task AuthAsync(string username) =>
        await IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<T> PostAsync<T>(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"POST {url}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private async Task<T> GetAsync<T>(string url) => (await _client.GetFromJsonAsync<Envelope<T>>(url))!.Data;

    private sealed record Envelope<T>(T Data);
    private sealed record IdNode(Guid Id);
    private sealed record TechnologyNode(Guid Id, int Months);
    private sealed record AchievementNode(Guid Id, Guid? PositionId, Guid? ProjectId, List<Guid> TechnologyIds, List<Guid> LogEntryIds);
    private sealed record ProposalNode(string Title, string? Situation, string Text, List<string> Missing);

    private sealed class FakeAi : ITextCompletion
    {
        public Result<string> Reply { get; set; } = Result<string>.Success("{}");
        public string? LastText { get; private set; }

        public Task<Result<string>> CompleteAsync(Guid userId, string instruction, string text, CancellationToken ct = default)
        {
            LastText = text;
            return Task.FromResult(Reply);
        }
    }
}
