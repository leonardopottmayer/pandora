using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetImports;

public sealed record GetImportsInput(Guid UserId);

/// <summary>The user's latest imports, newest first, with where each one stands.</summary>
[RequiresPermission(CareerPermissions.Imports.Read)]
public sealed class GetImportsQuery(GetImportsInput input) : QueryBase<GetImportsInput, IReadOnlyList<ImportDto>>(input);
