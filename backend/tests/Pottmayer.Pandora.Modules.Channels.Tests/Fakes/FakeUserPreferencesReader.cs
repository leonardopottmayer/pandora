using Pottmayer.Pandora.Modules.Identity.Abstractions.Models;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;

namespace Pottmayer.Pandora.Modules.Channels.Tests.Fakes;

/// <summary>Answers every user with the given language (null: no preferences row).</summary>
internal sealed class FakeUserPreferencesReader(string? language) : IUserPreferencesReader
{
    public Task<UserPreferencesSnapshot?> GetAsync(Guid userId, CancellationToken ct = default) =>
        Task.FromResult(language is null ? null : new UserPreferencesSnapshot("UTC", DayOfWeek.Sunday, language));
}
