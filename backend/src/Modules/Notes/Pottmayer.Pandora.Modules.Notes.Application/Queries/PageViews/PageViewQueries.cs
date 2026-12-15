using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Modules.Notes.Application.Dtos;
using Pottmayer.Pandora.Modules.Notes.Domain.Errors;
using Pottmayer.Pandora.Modules.Notes.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Notes.Application.Queries.PageViews;

// ---------- Recent pages ----------

public sealed record GetRecentPagesInput(Guid UserId, int Limit = 20);

/// <summary>The pages the user opened last, newest first.</summary>
[RequiresPermission(NotesPermissions.Pages.Read)]
public sealed class GetRecentPagesQuery(GetRecentPagesInput input) : QueryBase<GetRecentPagesInput, IReadOnlyList<PageSummaryDto>>(input);

public sealed class GetRecentPagesQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetRecentPagesQuery, IReadOnlyList<PageSummaryDto>>
{
    protected override async Task<Result<IReadOnlyList<PageSummaryDto>>> HandleAsync(GetRecentPagesQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var pages = await factory.ExecuteAsync(NotesModule.DatabaseKey, async (ctx, token) =>
        {
            var recent = await ctx.AcquireRepository<IPageRepository>().GetRecentForUserAsync(input.UserId, Math.Clamp(input.Limit, 1, 50), token);
            IReadOnlyList<PageSummaryDto> list = [.. recent.Select(PageSummaryDto.From)];
            return list;
        }, cancellationToken: ct);
        return Ok(pages);
    }
}

// ---------- Public link: no sign-in, nothing but the page ----------

public sealed record GetPublicPageInput(string Token);

/// <summary>The page behind a public link. Anyone with the link reads it; no user is involved.</summary>
public sealed class GetPublicPageQuery(GetPublicPageInput input) : QueryBase<GetPublicPageInput, PublicPageDto>(input);

public sealed class GetPublicPageQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetPublicPageQuery, PublicPageDto>
{
    protected override async Task<Result<PublicPageDto>> HandleAsync(GetPublicPageQuery request, CancellationToken ct)
    {
        var token = request.Input.Token;
        if (string.IsNullOrWhiteSpace(token) || token.Length > 64)
            return Fail(PageErrors.NotFound);
        var page = await factory.ExecuteAsync(NotesModule.DatabaseKey, (ctx, t) =>
            ctx.AcquireRepository<IPageRepository>().FindByPublicTokenAsync(token, t), cancellationToken: ct);
        return page is null ? Fail(PageErrors.NotFound) : Ok(PublicPageDto.From(page));
    }
}

public sealed record GetPublicMediaInput(string Token, Guid MediaId, bool Thumbnail = false);

/// <summary>
/// An image or file a public page shows: served only when the page itself uses it (its blocks or its
/// cover), so a public link opens nothing else of the library.
/// </summary>
public sealed class GetPublicMediaQuery(GetPublicMediaInput input) : QueryBase<GetPublicMediaInput, MediaContentDto>(input);

public sealed class GetPublicMediaQueryHandler(IUnitOfWorkFactory factory, ILibrary library)
    : QueryHandlerBase<GetPublicMediaQuery, MediaContentDto>
{
    protected override async Task<Result<MediaContentDto>> HandleAsync(GetPublicMediaQuery request, CancellationToken ct)
    {
        var input = request.Input;
        if (string.IsNullOrWhiteSpace(input.Token) || input.Token.Length > 64)
            return Fail(MediaErrors.NotFound);

        var ownerId = await factory.ExecuteAsync(NotesModule.DatabaseKey, async (ctx, token) =>
        {
            var page = await ctx.AcquireRepository<IPageRepository>().FindByPublicTokenAsync(input.Token, token);
            if (page is null)
                return (Guid?)null;
            var uses = await ctx.AcquireRepository<IPageMediaRepository>().GetByPageAsync(page.Id, token);
            return uses.Any(use => use.MediaId == input.MediaId) ? page.UserId : null;
        }, cancellationToken: ct);

        var content = ownerId is { } owner ? await library.OpenAsync(owner, input.MediaId, input.Thumbnail, ct) : null;
        return content is null ? Fail(MediaErrors.NotFound) : Ok(MediaContentDto.From(content));
    }
}
