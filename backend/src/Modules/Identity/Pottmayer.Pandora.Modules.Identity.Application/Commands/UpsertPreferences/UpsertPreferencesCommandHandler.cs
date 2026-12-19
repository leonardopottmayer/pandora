using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Identity.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.UpsertPreferences;

public sealed class UpsertPreferencesCommandHandler(IUnitOfWorkFactory factory)
    : CommandHandlerBase<UpsertPreferencesCommand, UserPreferencesDto>
{
    protected override async Task<Result<UserPreferencesDto>> HandleAsync(
        UpsertPreferencesCommand request, CancellationToken ct)
    {
        var input = request.Input;

        if (!AppTheme.IsSupported(input.Theme))
            return Fail(UserErrors.InvalidTheme(input.Theme));

        if (!AppLanguage.IsSupported(input.Language))
            return Fail(UserErrors.InvalidLanguage(input.Language));

        if (!TimeZoneInfo.TryFindSystemTimeZoneById(input.TimeZone, out _))
            return Fail(UserErrors.InvalidTimeZone(input.TimeZone));

        if (!Enum.TryParse<DayOfWeek>(input.WeekStartsOn, ignoreCase: true, out var weekStartsOn)
            || !weekStartsOn.ToString().Equals(input.WeekStartsOn, StringComparison.OrdinalIgnoreCase))
            return Fail(UserErrors.InvalidWeekStartsOn(input.WeekStartsOn));

        if (!AppPalette.IsSupported(input.Palette))
            return Fail(UserErrors.InvalidPalette(input.Palette));

        if (input.AccentColor is not null && !Regex.IsMatch(input.AccentColor, "^#[0-9a-fA-F]{6}$"))
            return Fail(UserErrors.InvalidAccentColor(input.AccentColor));

        // The keys are the web app's screens: it ignores one it does not know or the user may not open.
        var shortcuts = input.MobileShortcuts?.ToArray();
        if (shortcuts is not null && (shortcuts.Length > 4
            || shortcuts.Distinct().Count() != shortcuts.Length
            || shortcuts.Any(k => string.IsNullOrWhiteSpace(k) || k.Length > 64)))
            return Fail(UserErrors.InvalidMobileShortcuts);

        var theme = AppTheme.FromValue(input.Theme);
        var palette = AppPalette.FromValue(input.Palette);
        var accentColor = input.AccentColor?.ToLowerInvariant();
        var language = AppLanguage.FromValue(input.Language);

        var user = await factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            var repo = ctx.AcquireRepository<IUserRepository>();

            var user = await repo.FindByIdWithPreferencesAsync(input.UserId, token);
            if (user is null)
                return null;

            user.UpdatePreferences(theme, language, input.TimeZone, weekStartsOn, palette, accentColor, shortcuts);
            await repo.UpdateAsync(user, token);
            return user;
        }, cancellationToken: ct);

        if (user is null)
            return Fail(UserErrors.NotFound);

        var prefs = user.Preferences!;
        return Ok(new UserPreferencesDto(
            prefs.Theme.Value,
            prefs.Language.Value,
            prefs.TimeZone,
            prefs.WeekStartsOn.ToString().ToLowerInvariant(),
            prefs.Palette.Value,
            prefs.AccentColor,
            prefs.MobileShortcuts));
    }
}
