using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;

/// <summary>Keyed by the user id.</summary>
public interface IFinancesPreferencesRepository : IStandardRepository<FinancesPreferences, Guid>;
