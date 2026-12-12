using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.SystemPacks;

/// <summary>
/// Brings the system packs in the database to what the code declares (<see cref="SystemPackFiles"/>): a new pack is
/// created, one whose revision went up is synced item by item (ids kept), and an active one the code no longer has is
/// retired, so boards keep drawing it. A pack whose revision did not change is not touched.
/// </summary>
public sealed class SystemPackSync(IUnitOfWorkFactory factory, TimeProvider timeProvider)
{
    public Task<SystemPackSyncResult> RunAsync(CancellationToken ct) => RunAsync(SystemPackFiles.Load(), ct);

    public Task<SystemPackSyncResult> RunAsync(IReadOnlyList<SystemPackFile> files, CancellationToken ct) =>
        factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (context, token) =>
        {
            var packs = context.AcquireRepository<IPackRepository>();
            // Read without tracking: only a retired pack is saved back as it is; a synced one is loaded again with its items.
            var stored = (await packs.ListSystemAsync(token)).ToDictionary(p => p.Id);
            var result = new SystemPackSyncResult();

            foreach (var file in files)
            {
                if (!stored.TryGetValue(file.Id, out var current))
                {
                    var created = Pack.CreateSystem(
                        file.Id, file.Key, file.Name, file.Description, file.PackAccess, file.Revision, file.Specs(), timeProvider);
                    if (!created.IsSuccess) throw Invalid(file, created.Errors[0].Message);
                    await packs.AddAsync(created.Value!);
                    result.Created.Add(file.Key);
                }
                else if (file.Revision > current.Revision)
                {
                    var pack = (await packs.FindWithItemsAsync(file.Id, token))!;
                    if (pack.Sync(file.Name, file.Description, file.PackAccess, file.Revision, file.Specs(), timeProvider) is { } error)
                        throw Invalid(file, error.Message);
                    result.Updated.Add(file.Key);
                }
                else if (file.Revision < current.Revision)
                    throw Invalid(file, $"its revision {file.Revision} is below the stored {current.Revision}");
            }

            var declared = files.Select(f => f.Id).ToHashSet();
            foreach (var gone in stored.Values.Where(p => !declared.Contains(p.Id) && p.Status == PackStatus.Active))
            {
                gone.Retire(timeProvider);
                await packs.UpdateAsync(gone);
                result.Retired.Add(gone.Key);
            }

            return result;
        }, cancellationToken: ct);

    private static InvalidOperationException Invalid(SystemPackFile file, string problem) =>
        new($"The system pack {file.Key} is invalid: {problem}.");
}

public sealed class SystemPackSyncResult
{
    public List<string> Created { get; } = [];
    public List<string> Updated { get; } = [];
    public List<string> Retired { get; } = [];
}
