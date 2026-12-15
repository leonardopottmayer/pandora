using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Study.Persistence.Repositories;

public sealed class StudySettingsRepository(IDataContextAccessor accessor)
    : StandardRepository<StudySettings, Guid>(accessor), IStudySettingsRepository
{
    public Task<StudySettings?> FindForUserAsync(Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(s => s.UserId == userId, ct);

    public async Task<IReadOnlyList<StudySettings>> ListWithReminderAsync(CancellationToken ct = default) =>
        await Queryable().Where(s => s.ReminderEnabled).ToListAsync(ct);
}
