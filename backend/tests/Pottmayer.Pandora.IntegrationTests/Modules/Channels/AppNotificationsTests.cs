using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Channels.Abstractions;
using Pottmayer.Pandora.Modules.Channels.Contracts;
using Pottmayer.Tars.Messaging.Abstractions;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Channels;

/// <summary>
/// The bell against a real database and the real event stream: a process start, step and end reaching an
/// open SSE connection, reading and deleting over HTTP, and one user never seeing another's notifications.
/// </summary>
[Collection("Integration")]
public sealed class AppNotificationsTests : IAsyncLifetime
{
    private const string Url = "/api/v1/channels/app-notifications";
    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public AppNotificationsTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private sealed record Envelope<T>(T Data);
    private sealed record Node(Guid Id, string Category, string? ProcessKey, string? State, int? Step, int? Steps,
        string Title, string? Link, bool Read);
    private sealed record Page(List<Node> Items, int Unread);

    [Fact]
    public async Task A_process_reaches_the_open_stream_and_ends_as_one_unread_row()
    {
        var user = await AuthAsync("proc");
        using var stream = await OpenStreamAsync();

        await NotifierAsync(n => n.StartAsync(user, "career.import", "career.import:1", "channel-test", Empty, "/career", steps: 2));
        await NotifierAsync(n => n.StepAsync(user, "career.import:1", "channel-test", Empty, step: 1));
        await NotifierAsync(n => n.FinishAsync(user, "career.import:1", succeeded: true, "channel-test", Empty));

        var received = await stream.ReadUntilAsync(text => Count(text, "\"type\":\"notifications.changed\"") >= 3);
        Assert.Contains("\"state\":\"done\"", received);

        var page = await GetAsync();
        var row = Assert.Single(page.Items);
        Assert.Equal("done", row.State);
        Assert.Equal("/career", row.Link);
        Assert.False(row.Read);
        Assert.Equal(1, page.Unread);
    }

    [Fact]
    public async Task A_notify_request_lands_in_the_bell_once_and_still_queues_the_rest()
    {
        var user = await AuthAsync("notify");
        var @event = new NotifyUserRequested(Guid.NewGuid(), DateTimeOffset.UtcNow, user, "agenda.reminder",
            "agenda.reminder.due", Locale: null, Channels: null,
            new Dictionary<string, string> { ["title"] = "Dentist", ["when"] = "10:00" }, Guid.NewGuid());

        using (var scope = _factory.Services.CreateScope())
        {
            var handler = scope.ServiceProvider.GetRequiredService<IIntegrationEventHandler<NotifyUserRequested>>();
            await handler.HandleAsync(@event);
            await handler.HandleAsync(@event); // redelivered
        }

        var row = Assert.Single((await GetAsync()).Items);
        Assert.Equal("agenda.reminder", row.Category);
        Assert.Null(row.State);
    }

    [Fact]
    public async Task Reading_and_deleting_answer_the_unread_left_and_stay_with_the_owner()
    {
        var user = await AuthAsync("reader");
        for (var i = 1; i <= 3; i++)
            await NotifierAsync(n => n.StartAsync(user, "career.import", $"k{i}", "channel-test", Empty));
        var ids = (await GetAsync()).Items.Select(n => n.Id).ToList();

        var left = await PostAsync<int>($"{Url}/read", new { ids = new[] { ids[0] } });
        Assert.Equal(2, left);

        var other = _factory.CreateClient();
        await IdentityHelper.AuthenticateAsync(other, _factory.ConnectionString, "intruder@example.com", "intruder");
        Assert.Empty((await other.GetFromJsonAsync<Envelope<Page>>(Url))!.Data.Items);
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"{Url}/{ids[1]}")).StatusCode);

        var delete = await _client.DeleteAsync($"{Url}/{ids[1]}");
        Assert.True(delete.IsSuccessStatusCode, await delete.Content.ReadAsStringAsync());
        Assert.Equal(0, await PostAsync<int>($"{Url}/read-all", new { }));
        Assert.Equal(2, (await GetAsync()).Items.Count);
    }

    [Fact]
    public async Task The_stream_refuses_an_anonymous_client()
    {
        var response = await _factory.CreateClient().GetAsync("/api/v1/events");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static readonly Dictionary<string, string> Empty = [];

    private async Task<Guid> AuthAsync(string username)
    {
        await IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT id FROM identity.idt001_user WHERE username = $1", conn);
        cmd.Parameters.AddWithValue(username);
        return (Guid)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task NotifierAsync(Func<IProcessNotifier, Task> act)
    {
        using var scope = _factory.Services.CreateScope();
        await act(scope.ServiceProvider.GetRequiredService<IProcessNotifier>());
    }

    private async Task<Page> GetAsync() => (await _client.GetFromJsonAsync<Envelope<Page>>(Url))!.Data;

    private async Task<T> PostAsync<T>(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"{url}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private static int Count(string text, string part) => text.Split(part).Length - 1;

    private async Task<EventStream> OpenStreamAsync()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/events");
        request.Headers.Authorization = _client.DefaultRequestHeaders.Authorization;
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        Assert.True(response.IsSuccessStatusCode, $"events: {(int)response.StatusCode}");
        return new EventStream(response, new StreamReader(await response.Content.ReadAsStreamAsync()));
    }

    private sealed class EventStream(HttpResponseMessage response, StreamReader reader) : IDisposable
    {
        private readonly System.Text.StringBuilder _seen = new();

        public async Task<string> ReadUntilAsync(Func<string, bool> done)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            while (!done(_seen.ToString()))
            {
                var line = await reader.ReadLineAsync(timeout.Token) ?? throw new EndOfStreamException(_seen.ToString());
                _seen.AppendLine(line);
            }
            return _seen.ToString();
        }

        public void Dispose() { reader.Dispose(); response.Dispose(); }
    }
}
