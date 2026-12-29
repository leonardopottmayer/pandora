using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.DeleteCollection;

public sealed record DeleteCollectionInput(Guid UserId, Guid CollectionId);

/// <summary>Deletes a collection. Its transactions stay in the ledger; only the links go, by cascade in the database.</summary>
[RequiresPermission(FinancesPermissions.Collections.Delete)]
public sealed class DeleteCollectionCommand(DeleteCollectionInput input)
    : CommandBase<DeleteCollectionInput, bool>(input);
