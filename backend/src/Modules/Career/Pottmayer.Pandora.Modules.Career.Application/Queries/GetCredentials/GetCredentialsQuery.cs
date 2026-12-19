using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetCredentials;

public sealed record GetCredentialsInput(Guid UserId);

/// <summary>The user's education, certifications, courses, languages and awards.</summary>
[RequiresPermission(CareerPermissions.Credentials.Read)]
public sealed class GetCredentialsQuery(GetCredentialsInput input) : QueryBase<GetCredentialsInput, IReadOnlyList<CredentialDto>>(input);
