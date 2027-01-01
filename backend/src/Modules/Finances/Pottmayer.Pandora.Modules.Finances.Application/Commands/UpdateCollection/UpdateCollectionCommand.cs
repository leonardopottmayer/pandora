using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateCollection;

public sealed record UpdateCollectionInput(Guid UserId, Guid CollectionId, string Name, string? Color);

/// <summary>Renames and/or recolors a collection.</summary>
[RequiresPermission(FinancesPermissions.Collections.Update)]
public sealed class UpdateCollectionCommand(UpdateCollectionInput input)
    : CommandBase<UpdateCollectionInput, CollectionDto>(input);
