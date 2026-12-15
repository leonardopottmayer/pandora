using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Files.Application.Queries.GetTags;

public sealed record GetTagsInput(Guid UserId);

[RequiresPermission(FilesPermissions.Library.Read)]
public sealed class GetTagsQuery(GetTagsInput input) : QueryBase<GetTagsInput, IReadOnlyList<TagDto>>(input);
