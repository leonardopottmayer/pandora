using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Notes.Abstractions.Capture;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.SaveToNotes;

public sealed class SaveToNotesCommandHandler(
    IUnitOfWorkFactory factory, INoteCapture notes, IUserPreferencesReader preferences, TimeProvider timeProvider)
    : CommandHandlerBase<SaveToNotesCommand, SavedToNotesDto>
{
    protected override async Task<Result<SavedToNotesDto>> HandleAsync(SaveToNotesCommand request, CancellationToken ct)
    {
        var i = request.Input;
        var text = await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var radarItems = ctx.AcquireRepository<IRadarItemRepository>();
            if (await radarItems.FindForUserAsync(i.RadarItemId, i.UserId, token) is not { } radarItem) return null;
            var item = (await ctx.AcquireRepository<IItemRepository>().GetByIdAsync(radarItem.ItemId, token))!;
            radarItem.Mark(null, false, true, null, timeProvider);
            await radarItems.UpdateAsync(radarItem, token);
            var summary = radarItem.Summary ?? item.Excerpt;
            return $"{item.Title}\n{item.Url}" + (string.IsNullOrWhiteSpace(summary) ? "" : $"\n\n{summary}");
        }, cancellationToken: ct);
        if (text is null) return Fail([RadarErrors.ItemNotFound]);

        var locale = (await preferences.GetAsync(i.UserId, ct))?.Language ?? "en";
        // The radar item id is the capture's message id, so a second save is a duplicate, not a second note.
        var captured = await notes.CaptureAsync(new NoteCaptureRequest(i.UserId, i.RadarItemId, text, timeProvider.GetUtcNow(), locale), ct);
        return captured.IsFailure ? Fail([.. captured.Errors]) : Ok(new SavedToNotesDto(captured.Value!.PageId, captured.Value.Title));
    }
}
