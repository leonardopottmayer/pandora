using Pottmayer.Tars.Web.Realtime.Abstractions;

namespace Pottmayer.Pandora.Modules.Channels.Tests.Fakes;

/// <summary>Records what would be pushed to the open tabs.</summary>
internal sealed class FakeRealtimePublisher : IRealtimePublisher
{
    public List<(RealtimeTarget Target, string Type, object? Data)> Published { get; } = [];

    public Task<RealtimeMessage> PublishAsync(
        RealtimeTarget target, string type, object? data, int version = 1, string? id = null,
        DateTimeOffset? timestamp = null, CancellationToken cancellationToken = default)
    {
        Published.Add((target, type, data));
        return Task.FromResult(new RealtimeMessage(id ?? Guid.NewGuid().ToString(), type, version, timestamp ?? DateTimeOffset.UnixEpoch, null));
    }
}
