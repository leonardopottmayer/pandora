using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetDocuments;

public sealed record GetDocumentsInput(Guid UserId);

/// <summary>The user's documents, the last changed first, with their content.</summary>
[RequiresPermission(CareerPermissions.Documents.Read)]
public sealed class GetDocumentsQuery(GetDocumentsInput input) : QueryBase<GetDocumentsInput, IReadOnlyList<DocumentDto>>(input);
