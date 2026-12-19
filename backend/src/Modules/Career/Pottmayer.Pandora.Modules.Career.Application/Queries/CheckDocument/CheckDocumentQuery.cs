using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.CheckDocument;

public sealed record CheckDocumentInput(Guid UserId, string Content, RuleSet Rules);

/// <summary>Checks a document's content against rules (spec §9.1); the warnings never block anything.</summary>
[RequiresPermission(CareerPermissions.Documents.Read)]
public sealed class CheckDocumentQuery(CheckDocumentInput input) : QueryBase<CheckDocumentInput, IReadOnlyList<Pottmayer.Pandora.Modules.Career.Domain.Services.DocumentWarning>>(input);
