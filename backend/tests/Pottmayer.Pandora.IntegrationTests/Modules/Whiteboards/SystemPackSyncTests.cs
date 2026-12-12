using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.SystemPacks;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Whiteboards;

/// <summary>The startup sync of the system packs against the real schema.</summary>
[Collection("Integration")]
public sealed class SystemPackSyncTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private static readonly Guid PackId = Guid.Parse("019b1f00-0000-7000-8000-0000000fffff");

    public Task InitializeAsync() => factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task The_packs_in_the_code_are_valid_and_all_created()
    {
        var result = await SyncAsync(SystemPackFiles.Load());

        Assert.Equal(
            ["agile", "ai", "aws", "azure", "basic", "bpmn", "dfd", "er", "flowchart", "gcp", "ideation", "kubernetes", "lucide", "meetings", "mindmap", "org", "presentations", "research", "simple-icons", "strategy", "uml", "vsm", "wireframe"],
            result.Created.Order());
        var (shapes, icons) = await ReadAsync(async packs => (
            await packs.ListItemsAsync(Guid.Parse("019b1f00-0000-7000-8000-000000000013"), PackItemKind.Shape),
            await packs.ListItemsAsync(Guid.Parse("019b1f00-0000-7000-8000-000000000001"), PackItemKind.Icon)));
        Assert.Equal("class", shapes[0].Key);
        Assert.True(icons.Count > 2000);

        var again = await SyncAsync(SystemPackFiles.Load());
        Assert.Empty(again.Created.Concat(again.Updated).Concat(again.Retired));
    }

    [Fact]
    public async Task A_raised_revision_syncs_items_keeping_ids_and_a_pack_gone_from_the_code_is_retired()
    {
        await SyncAsync([File(1, ("a", "{}"), ("b", "{}"))]);
        var before = await ReadAsync(packs => packs.FindItemAsync(PackId, PackItemKind.Icon, "a"));

        // Same revision: the file's changes wait for a raised revision.
        Assert.Empty((await SyncAsync([File(1, ("a", "{\"v\":2}"))])).Updated);

        Assert.Equal(["test"], (await SyncAsync([File(2, ("a", "{\"v\":2}"), ("c", "{}"))])).Updated);
        var (a, b, keys) = await ReadAsync(async packs => (
            await packs.FindItemAsync(PackId, PackItemKind.Icon, "a"),
            await packs.FindItemAsync(PackId, PackItemKind.Icon, "b"),
            (await packs.ListItemsAsync(PackId, PackItemKind.Icon)).Select(i => i.Key).ToList()));
        Assert.Equal(before!.Id, a!.Id);
        Assert.Equal(2, JsonDocument.Parse(a.Data).RootElement.GetProperty("v").GetInt32());
        Assert.Null(b);
        Assert.Equal(["a", "c"], keys);

        await Assert.ThrowsAsync<InvalidOperationException>(() => SyncAsync([File(1)]));

        Assert.Equal(["test"], (await SyncAsync([])).Retired);
        Assert.Equal(PackStatus.Retired, (await ReadAsync(packs => packs.GetByIdAsync(PackId)))!.Status);
        Assert.Empty((await SyncAsync([])).Retired);
    }

    private static SystemPackFile File(int revision, params (string Key, string Data)[] items) =>
        new(PackId, "test", "Test", null, "free", revision,
            [.. items.Select(i => new SystemPackFileItem("icon", i.Key, i.Key, null, JsonDocument.Parse(i.Data).RootElement))]);

    private async Task<SystemPackSyncResult> SyncAsync(IReadOnlyList<SystemPackFile> files)
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<SystemPackSync>().RunAsync(files, CancellationToken.None);
    }

    private async Task<T> ReadAsync<T>(Func<IPackRepository, Task<T>> read)
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().ExecuteAsync(
            WhiteboardsModule.DatabaseKey, (context, _) => read(context.AcquireRepository<IPackRepository>()),
            cancellationToken: CancellationToken.None);
    }
}
