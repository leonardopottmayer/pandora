using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Whiteboards;

/// <summary>The Whiteboards mappings and repositories against the real schema.</summary>
[Collection("Integration")]
public sealed class WhiteboardsPersistenceTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private readonly Guid _userId = Guid.NewGuid();
    private static readonly TimeProvider Clock = TimeProvider.System;

    public Task InitializeAsync() => factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task A_save_from_a_stale_version_is_refused_and_a_kept_version_holds_the_replaced_document()
    {
        var board = Board.Create(_userId, "Plan", 0, Clock).Value!;
        await RunAsync(async c =>
        {
            await c.AcquireRepository<IBoardRepository>().AddAsync(board);
            await c.AcquireRepository<IBoardContentRepository>().AddAsync(BoardContent.Create(board.Id, """{"items":[]}""", Clock));
        });

        var (saved, stale, history) = await RunAsync(async c =>
        {
            var contents = c.AcquireRepository<IBoardContentRepository>();
            var now = Clock.GetUtcNow();
            var saved = await contents.ReplaceAsync(board.Id, 1, """{"items":[1]}""", now, new VersionToKeep(BoardVersionSource.Agent));
            var stale = await contents.ReplaceAsync(board.Id, 1, """{"items":[2]}""", now);
            var versions = c.AcquireRepository<IBoardVersionRepository>();
            await versions.KeepNamedAsync(board.Id, "Before review", now);
            return (saved, stale, await versions.ListAsync(board.Id, null, 10));
        });

        Assert.Equal(2, saved);
        Assert.Null(stale);
        Assert.Equal([2L, 1L], history.Select(v => v.Number));
        Assert.Equal(BoardVersionSource.Named, history[0].Source);
        Assert.Equal(BoardVersionSource.Agent, history[1].Source);
        var first = await RunAsync(c => c.AcquireRepository<IBoardVersionRepository>().FindAsync(board.Id, 1));
        Assert.Equal("""{"items": []}""", first!.Document);
    }

    [Fact]
    public async Task Pictures_templates_images_and_blobs_round_trip_and_stay_with_their_owner()
    {
        var board = Board.Create(_userId, "Plan", 0, Clock).Value!;
        var other = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var storage = scope.ServiceProvider.GetRequiredKeyedService<IFileStorage>(WhiteboardsModule.DatabaseKey);
            var key = await storage.SaveAsync("board.png", "image/png", [1, 2, 3]);
            Assert.Equal(new byte[] { 1, 2, 3 }, (await storage.GetAsync(key))!.Content);

            await RunAsync(async c =>
            {
                await c.AcquireRepository<IBoardRepository>().AddAsync(board);
                await c.AcquireRepository<IBoardPictureRepository>().AddAsync(
                    BoardPicture.Create(board.Id, storage.Backend, key, 3, -10, -20, 800, 600, Clock).Value!);
                await c.AcquireRepository<IUserTemplateRepository>().AddAsync(UserTemplate.Create(_userId, "Retro", "{}", Clock).Value!);
                await c.AcquireRepository<IUserTemplateRepository>().AddAsync(UserTemplate.Create(other, "Theirs", "{}", Clock).Value!);
                await c.AcquireRepository<IBoardImageRepository>().AddAsync(BoardImage.Create(
                    other, null, "cat.png", "image/png", 3, 1, 1, storage.Backend, key, null, Clock));
            });
        }

        var (picture, templates, images) = await RunAsync(async c => (
            await c.AcquireRepository<IBoardPictureRepository>().GetByIdAsync(board.Id),
            await c.AcquireRepository<IUserTemplateRepository>().ListForUserAsync(_userId),
            await c.AcquireRepository<IBoardImageRepository>().ListForUserAsync([Guid.Empty], _userId)));

        Assert.Equal((3, -10.0, 600.0), (picture!.DocumentVersion, picture.X, picture.H));
        Assert.Equal("Retro", Assert.Single(templates).Name);
        Assert.Empty(images);
    }

    [Fact]
    public async Task A_resynced_pack_keeps_its_item_ids_and_the_usable_packs_follow_access_grants_and_status()
    {
        var now = Clock.GetUtcNow();
        var free = Pack.CreateSystem(Guid.NewGuid(), "lucide", "Lucide", null, PackAccess.Free, 1,
            [Spec("monitor", 1), Spec("globe", 0)], Clock).Value!;
        var paid = Pack.CreateSystem(Guid.NewGuid(), "aws", "AWS", null, PackAccess.Granted, 1, [Spec("lambda", 0)], Clock).Value!;
        var expired = Pack.CreateSystem(Guid.NewGuid(), "gcp", "GCP", null, PackAccess.Granted, 1, [], Clock).Value!;
        var retired = Pack.CreateSystem(Guid.NewGuid(), "old", "Old", null, PackAccess.Free, 1, [], Clock).Value!;
        retired.Retire(Clock);
        var mine = Pack.CreateForUser(_userId, "lucide", "My Lucide", null, [Spec("monitor", 0)], Clock).Value!;
        var theirs = Pack.CreateForUser(Guid.NewGuid(), "theirs", "Theirs", null, [], Clock).Value!;

        await RunAsync(async c =>
        {
            var packs = c.AcquireRepository<IPackRepository>();
            foreach (var pack in new[] { free, paid, expired, retired, mine, theirs }) await packs.AddAsync(pack);
            var grants = c.AcquireRepository<IPackGrantRepository>();
            await grants.AddAsync(PackGrant.Create(paid, _userId, PackGrantSource.Purchase, now.AddDays(30), Clock).Value!);
            await grants.AddAsync(PackGrant.Create(expired, _userId, PackGrantSource.Purchase, now.AddMinutes(1), Clock).Value!);
        });

        var monitorId = free.Items.Single(i => i.Key == "monitor").Id;
        await RunAsync(async c =>
        {
            var loaded = (await c.AcquireRepository<IPackRepository>().FindWithItemsAsync(free.Id))!;
            Assert.Null(loaded.Sync("Lucide", null, PackAccess.Free, 2, [Spec("monitor", 1, "{\"v\":2}"), Spec("cloud", 2)], Clock));
        });

        var (usable, later, items, monitor, byKey, taken) = await RunAsync(async c =>
        {
            var packs = c.AcquireRepository<IPackRepository>();
            return (
                await packs.ListUsableAsync(_userId, now),
                await packs.ListUsableAsync(_userId, now.AddMinutes(5)),
                await packs.ListItemsAsync(free.Id, PackItemKind.Icon),
                await packs.FindItemAsync(free.Id, PackItemKind.Icon, "monitor"),
                await packs.FindByKeyAsync("lucide", _userId),
                await packs.KeyTakenAsync("aws", Guid.NewGuid()));
        });

        Assert.Equal(["aws", "gcp", "lucide", "lucide"], usable.Select(p => p.Key).Order());
        Assert.DoesNotContain(later, p => p.Key == "gcp");
        Assert.Equal(["monitor", "cloud"], items.Select(i => i.Key));
        Assert.Equal((monitorId, "{\"v\": 2}"), (monitor!.Id, monitor.Data));
        Assert.Equal(mine.Id, byKey!.Id);
        Assert.True(taken);
    }

    private static PackItemSpec Spec(string key, int position, string data = "{\"svg\":\"<svg/>\"}") =>
        new(PackItemKind.Icon, key, key, ["tag"], position, data);

    private Task RunAsync(Func<IDataContext, Task> work) =>
        RunAsync(async c => { await work(c); return true; });

    private async Task<T> RunAsync<T>(Func<IDataContext, Task<T>> work)
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>()
            .ExecuteAsync(WhiteboardsModule.DatabaseKey, (context, _) => work(context), cancellationToken: CancellationToken.None);
    }
}
