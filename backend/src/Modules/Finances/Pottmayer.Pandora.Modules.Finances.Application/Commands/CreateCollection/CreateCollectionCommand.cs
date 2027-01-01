using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateCollection;

public sealed record CreateCollectionInput(Guid UserId, string Name, string? Color);

/// <summary>Creates an empty collection.</summary>
[RequiresPermission(FinancesPermissions.Collections.Create)]
public sealed class CreateCollectionCommand(CreateCollectionInput input)
    : CommandBase<CreateCollectionInput, CollectionDto>(input);
