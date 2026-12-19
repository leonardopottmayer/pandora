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
/// Covers "Generate with AI" and "Refine" (spec §9.3) with a fake model: what the prompt carries (never a salary), ids
/// the user does not own dropped, warnings from the profile, nothing saved, and a bad answer failing.
/// </summary>
[Collection("Integration")]
public sealed class CareerDocumentAiTests : IAsyncLifetime
{
    private const string Url = "/api/v1/career";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly WebApplicationFactory<Program> _host;
    private readonly HttpClient _client;
    private readonly FakeAi _ai = new();

    public CareerDocumentAiTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<ITextCompletion>(_ai)));
        _client = _host.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public async Task DisposeAsync() { _client.Dispose(); await _host.DisposeAsync(); }

    [Fact]
    public async Task Generate_sends_the_records_but_never_a_salary_and_saves_nothing()
    {
        await AuthAsync("gen1");
        var company = await PostAsync<IdNode>($"{Url}/companies", new { name = "Acme" });
        var position = await PostAsync<IdNode>($"{Url}/positions", new { companyId = company.Id, title = "Backend engineer", employmentType = "clt", startDate = "2022-01-01" });
        await PostAsync<IdNode>($"{Url}/salaries", new { positionId = position.Id, effectiveFrom = "2022-01-01", amount = 12345.67m, currency = "BRL", period = "monthly" });
        var achievement = await PostAsync<IdNode>($"{Url}/achievements", new
        {
            positionId = position.Id, title = "Queue", format = "xyz", text = "Moved billing to a queue", language = "en",
        });
        var profile = await PostAsync<IdNode>($"{Url}/rule-profiles", new
        {
            name = "Backend EN", language = "en", achievementFormat = "any", requireMetric = true, instructions = "No buzzwords.",
        });
        _ai.Reply = Result<string>.Success($$"""
            {"header":{"fullName":"Ana"},"summary":"Backend engineer","sections":[{"kind":"experience","items":[{"positionId":"{{position.Id}}",
             "title":"Backend engineer","company":"Acme","bullets":[{"achievementId":"{{achievement.Id}}","text":"Moved billing to a queue"},
             {"achievementId":"{{Guid.NewGuid()}}","text":"Invented line"}]}]}]}
            """);

        var generated = await PostAsync<GeneratedNode>($"{Url}/documents/generate", new
        {
            ruleProfileId = profile.Id, language = "en", target = "Senior backend at Globex", instructions = "One page",
        });

        Assert.Contains("Moved billing to a queue", _ai.LastText);
        Assert.Contains($"[position {position.Id}] Backend engineer at Acme", _ai.LastText);
        Assert.DoesNotContain("12345", _ai.LastText);
        Assert.DoesNotContain("12345", _ai.LastInstruction);
        Assert.Contains("Senior backend at Globex", _ai.LastInstruction);
        Assert.Contains("No buzzwords.", _ai.LastInstruction);
        var bullets = generated.Content.Sections[0].Items![0].Bullets!;
        Assert.Equal([achievement.Id, null], bullets.Select(b => b.AchievementId));
        Assert.Equal(["require-metric", "require-metric"], generated.Warnings.Select(w => w.Rule));
        Assert.Empty(await GetAsync<List<IdNode>>($"{Url}/documents"));

        _ai.Reply = Result<string>.Success("I cannot write that.");
        var failed = await _client.PostAsJsonAsync($"{Url}/documents/generate", new { language = "en" });
        Assert.False(failed.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Refine_sends_the_resume_and_the_request_and_returns_new_content()
    {
        await AuthAsync("gen2");
        var content = new { summary = "Long summary", sections = new[] { new { kind = "text", title = "About", body = "Long" } } };
        _ai.Reply = Result<string>.Success("""{"summary":"Short","sections":[{"kind":"text","title":"About","body":"Short"}]}""");

        var refined = await PostAsync<GeneratedNode>($"{Url}/documents/refine", new { content, instruction = "shorter", language = "en" });

        Assert.Contains("Long summary", _ai.LastText);
        Assert.Contains("Request: shorter", _ai.LastText);
        Assert.Equal("Short", refined.Content.Summary);
        Assert.Empty(refined.Warnings);
        var empty = await _client.PostAsJsonAsync($"{Url}/documents/refine", new { content, instruction = " ", language = "en" });
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
    }

    [Fact]
    public async Task Generate_writes_the_LinkedIn_texts_which_save_without_a_template()
    {
        await AuthAsync("gen3");
        var linkedin = """{"sections":[{"kind":"headline","body":"Backend engineer"},{"kind":"about","body":"I build systems."}]}""";
        _ai.Reply = Result<string>.Success(linkedin);

        var generated = await PostAsync<GeneratedNode>($"{Url}/documents/generate", new { kind = "linkedin", language = "en" });

        Assert.Contains("\"kind\": \"headline\"", _ai.LastInstruction);
        Assert.Equal(["headline", "about"], generated.Content.Sections.Select(s => s.Kind));
        var saved = await PostAsync<IdNode>($"{Url}/documents", new
        {
            kind = "linkedin", title = "LinkedIn", templateKey = "classic", language = "en", content = generated.Content, origin = "ai",
        });
        var document = Assert.Single(await GetAsync<List<KindNode>>($"{Url}/documents"));
        Assert.Equal((saved.Id, "linkedin", (string?)null, "ai"), (document.Id, document.Kind, document.TemplateKey, document.Origin));
        var unknown = await _client.PostAsJsonAsync($"{Url}/documents/generate", new { kind = "twitter", language = "en" });
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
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
    private sealed record KindNode(Guid Id, string Kind, string? TemplateKey, string Origin);
    private sealed record BulletNode(Guid? AchievementId, string Text);
    private sealed record ItemNode(List<BulletNode>? Bullets);
    private sealed record SectionNode(string Kind, List<ItemNode>? Items);
    private sealed record ContentNode(string? Summary, List<SectionNode> Sections);
    private sealed record WarningNode(string Rule, string Subject);
    private sealed record GeneratedNode(ContentNode Content, List<WarningNode> Warnings);

    private sealed class FakeAi : ITextCompletion
    {
        public Result<string> Reply { get; set; } = Result<string>.Success("{}");
        public string LastText { get; private set; } = "";
        public string LastInstruction { get; private set; } = "";

        public Task<Result<string>> CompleteAsync(Guid userId, string instruction, string text, CancellationToken ct = default)
        {
            (LastInstruction, LastText) = (instruction, text);
            return Task.FromResult(Reply);
        }
    }
}
