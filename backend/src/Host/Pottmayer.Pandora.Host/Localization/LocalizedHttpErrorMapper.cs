using Pottmayer.Tars.Core.Localization.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Web.Http;
using Pottmayer.Tars.Web.Http.Abstractions;

namespace Pottmayer.Pandora.Host.Localization;

/// <summary>
/// Tars' Problem Details with the error code's message localized. Statuses follow the spec
/// (validation 400, business rule 422), as in <see cref="DefaultHttpErrorMapper"/>.
/// </summary>
public sealed class LocalizedHttpErrorMapper(IMessageProvider messages) : IHttpErrorMapper
{
    private const string InternalServerErrorKey = "tars.http.internal_server_error";

    public int MapToStatusCode(ErrorType errorType) => errorType switch
    {
        ErrorType.NotFound     => 404,
        ErrorType.Validation   => 400,
        ErrorType.Business     => 422,
        ErrorType.Conflict     => 409,
        ErrorType.Unauthorized => 401,
        ErrorType.Forbidden    => 403,
        _                      => 500
    };

    public HttpProblem Map(Error error)
    {
        var status = MapToStatusCode(error.Type);
        return new HttpProblem
        {
            Title  = DefaultHttpErrorMapper.TitleFor(status),
            Status = status,
            // Metadata values fill the localized message's {0}, {1} (a query error names its condition or position).
            Detail = messages.Get(error.Code, fallback: error.Message, [.. (error.Metadata?.Values ?? []).Select(v => v ?? string.Empty)]),
            Code   = error.Code,
            Errors = BuildErrors(error)
        };
    }

    public HttpProblem Map(Exception exception) => new()
    {
        Title  = DefaultHttpErrorMapper.TitleFor(500),
        Status = 500,
        Detail = messages.Get(InternalServerErrorKey),
        Code   = TarsErrorCodes.InternalServerError
    };

    private static IReadOnlyList<HttpProblemError>? BuildErrors(Error error)
    {
        if (error.Type != ErrorType.Validation || error.Metadata is not { Count: > 0 })
            return null;

        return error.Metadata
            .Select(kv => new HttpProblemError(HttpProblemError.PointerFor(kv.Key), kv.Value?.ToString() ?? string.Empty))
            .ToList();
    }
}
