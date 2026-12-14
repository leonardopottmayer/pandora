using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;

public interface IStudySettingsRepository : IStandardRepository<StudySettings, Guid>
{
    Task<StudySettings?> FindForUserAsync(Guid userId, CancellationToken ct = default);

    Task<IReadOnlyList<StudySettings>> ListWithReminderAsync(CancellationToken ct = default);
}
