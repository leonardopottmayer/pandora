using System.Net;
using System.Net.Http.Json;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Career;

/// <summary>
/// Covers Career rule profiles and documents (spec §9.1, §9.2): the document keeps a copy of the rules it was saved
/// with, a copy keeps its original's rules, the check endpoint, and owner scoping.
/// </summary>
[Collection("Integration")]
public sealed class CareerDocumentTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private const string Url = "/api/v1/career";

    private readonly HttpClient _client = factory.CreateClient();

    public Task InitializeAsync() => factory.ResetDatabaseAsync();
    public Task DisposeAsync() { _client.Dispose(); return Task.CompletedTask; }

    private static object Content(string bullet) => new
    {
        header = new { fullName = "Ana", contacts = new[] { new { label = "Email", value = "ana@example.com" } } },
        sections = new object[]
        {
            new { kind = "experience", items = new[] { new { title = "Engineer", company = "Acme", bullets = new[] { new { text = bullet } } } } },
            new { kind = "skills", groups = new[] { new { label = "Backend", items = new[] { "C#" } } } },
        },
    };

    private static object Profile(string name, bool requireMetric) => new
    {
        name, language = "en", maxPages = 1, minAchievementsPerPosition = 1, maxAchievementsPerPosition = 3, achievementFormat = "any", requireMetric,
    };

    [Fact]
    public async Task A_document_keeps_the_rules_it_was_saved_with()
    {
        await AuthAsync("doc1");
        var profile = await PostAsync<ProfileNode>($"{Url}/rule-profiles", Profile("Backend EN", requireMetric: true));
        var document = await PostAsync<DocumentNode>($"{Url}/documents", new
        {
            kind = "resume", title = "Acme 2026", note = "For Acme", target = "Senior backend", templateKey = "classic", language = "en",
            ruleProfileId = profile.Id, content = Content("Built the billing"),
        });
        Assert.True(document.Rules!.Value.GetProperty("requireMetric").GetBoolean());
        Assert.Equal("Built the billing", document.Content.Sections[0].Items![0].Bullets![0].Text);

        // Editing the profile does not change the saved copy; a copy of the document keeps it too.
        var edited = await _client.PutAsJsonAsync($"{Url}/rule-profiles/{profile.Id}", Profile("Backend EN", requireMetric: false));
        Assert.True(edited.IsSuccessStatusCode);
        var copy = await PostAsync<DocumentNode>($"{Url}/documents", new
        {
            kind = "resume", title = "Acme 2026 (copy)", templateKey = "compact", language = "en", ruleProfileId = profile.Id,
            content = Content("Built the billing"), copiedFromId = document.Id,
        });
        Assert.True(copy.Rules!.Value.GetProperty("requireMetric").GetBoolean());
        Assert.Equal(document.Id, copy.CopiedFromId);

        var warnings = await PostAsync<List<WarningNode>>($"{Url}/documents/check", new { content = Content("Built the billing"), rules = copy.Rules });
        Assert.Equal("require-metric", Assert.Single(warnings).Rule);

        // Choosing the profile again on update keeps the copy; deleting the profile leaves it too.
        var updated = await _client.PutAsJsonAsync($"{Url}/documents/{document.Id}", new
        {
            kind = "resume", title = "Acme 2026", templateKey = "two-column", language = "en", ruleProfileId = profile.Id, content = Content("Cut 40%"),
        });
        Assert.True(updated.IsSuccessStatusCode);
        Assert.True((await _client.DeleteAsync($"{Url}/rule-profiles/{profile.Id}")).IsSuccessStatusCode);
        var listed = (await GetAsync<List<DocumentNode>>($"{Url}/documents")).Single(d => d.Id == document.Id);
        Assert.Null(listed.RuleProfileId);
        Assert.True(listed.Rules!.Value.GetProperty("requireMetric").GetBoolean());
        Assert.Equal("two-column", listed.TemplateKey);
    }

    [Fact]
    public async Task Bad_content_is_refused_and_documents_belong_to_their_owner()
    {
        await AuthAsync("doc2");
        var bad = await _client.PostAsJsonAsync($"{Url}/documents", new
        {
            kind = "resume", title = "x", templateKey = "classic", language = "en", content = new { summary = "no sections" },
        });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var document = await PostAsync<DocumentNode>($"{Url}/documents", new
        {
            kind = "resume", title = "Mine", templateKey = "classic", language = "en", content = Content("x"),
        });
        Assert.Null(document.Rules);

        await AuthAsync("doc2-other");
        Assert.Empty(await GetAsync<List<DocumentNode>>($"{Url}/documents"));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"{Url}/documents/{document.Id}")).StatusCode);
        var copy = await _client.PostAsJsonAsync($"{Url}/documents", new
        {
            kind = "resume", title = "Stolen", templateKey = "classic", language = "en", content = Content("x"), copiedFromId = document.Id,
        });
        Assert.Equal(HttpStatusCode.NotFound, copy.StatusCode);
    }

    private async Task AuthAsync(string username) =>
        await IdentityHelper.AuthenticateAsync(_client, factory.ConnectionString, $"{username}@example.com", username);

    private async Task<T> PostAsync<T>(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"POST {url}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private async Task<T> GetAsync<T>(string url) => (await _client.GetFromJsonAsync<Envelope<T>>(url))!.Data;

    private sealed record Envelope<T>(T Data);
    private sealed record ProfileNode(Guid Id);
    private sealed record BulletNode(string Text);
    private sealed record ItemNode(List<BulletNode>? Bullets);
    private sealed record SectionNode(string Kind, List<ItemNode>? Items);
    private sealed record ContentNode(List<SectionNode> Sections);
    private sealed record DocumentNode(Guid Id, string? TemplateKey, Guid? RuleProfileId, Guid? CopiedFromId, System.Text.Json.JsonElement? Rules, ContentNode Content);
    private sealed record WarningNode(string Rule, string Subject);
}
