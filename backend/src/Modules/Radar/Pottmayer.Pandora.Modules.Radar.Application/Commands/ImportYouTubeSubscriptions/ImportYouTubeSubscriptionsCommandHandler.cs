using Pottmayer.Pandora.Modules.Integrations.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.ImportYouTubeSubscriptions;

/// <remarks>The new sources are not fetched here: the fetch job takes them on its next tick (they are due at once).</remarks>
public sealed class ImportYouTubeSubscriptionsCommandHandler(
    IUnitOfWorkFactory factory, IExternalCredentialProvider credentials, IYouTubeSubscriptions subscriptions, TimeProvider timeProvider)
    : CommandHandlerBase<ImportYouTubeSubscriptionsCommand, ImportResultDto>
{
    protected override async Task<Result<ImportResultDto>> HandleAsync(ImportYouTubeSubscriptionsCommand request, CancellationToken ct)
    {
        var i = request.Input;
        var token = await credentials.GetAccessTokenAsync(i.UserId, i.AccountId, ct);
        if (token.IsFailure) return Fail([.. token.Errors]);
        IReadOnlyList<ResolvedSource> channels;
        try
        {
            channels = await subscriptions.ListAsync(token.Value!.Token, ct);
        }
        catch (HttpRequestException)
        {
            return Fail([RadarErrors.CannotResolve]);
        }

        var result = await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, tk) =>
        {
            if (await ctx.AcquireRepository<IRadarRepository>().FindForUserAsync(i.RadarId, i.UserId, tk) is null)
                return Result<ImportResultDto>.Failure([RadarErrors.NotFound]);
            var sources = ctx.AcquireRepository<ISourceRepository>();
            var (followed, already) = (0, 0);
            foreach (var channel in channels)
            {
                if (await sources.ExistsAsync(i.RadarId, "youtube", channel.Config, tk)) { already++; continue; }
                var created = Source.Create(i.UserId, i.RadarId, "youtube", channel.Name, channel.IconUrl, channel.Config, null, i.Delivery, i.IntervalMinutes, timeProvider);
                if (created.IsFailure) return Result<ImportResultDto>.Failure([.. created.Errors]);
                await sources.AddAsync(created.Value!, tk);
                followed++;
            }
            return Result<ImportResultDto>.Success(new ImportResultDto(followed, already));
        }, cancellationToken: ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
