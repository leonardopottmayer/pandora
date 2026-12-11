using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;

/// <summary>Projects, always loaded with their members.</summary>
public interface IProjectRepository : IStandardRepository<Project, Guid>
{
    /// <summary>The project with this key, or one it had before a rename (prj026).</summary>
    Task<Project?> FindByKeyAsync(string key, CancellationToken ct = default);

    Task<Project?> FindByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>The projects <paramref name="userId"/> is a member of, archived or not.</summary>
    Task<IReadOnlyList<Project>> ListForMemberAsync(Guid userId, bool archived, CancellationToken ct = default);

    /// <summary>Whether a project (other than <paramref name="exceptProjectId"/>) has this key now or had it before.</summary>
    Task<bool> KeyExistsAsync(string key, Guid? exceptProjectId = null, CancellationToken ct = default);

    /// <summary>Takes the project's next item number in one statement, so two creates never get the same one.</summary>
    Task<int> NextItemNumberAsync(Guid projectId, CancellationToken ct = default);
}
